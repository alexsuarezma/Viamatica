using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using StarterKit.Project.App.Shared.Security;
using StarterKit.Project.EntityFrameworkCore.Encryption;

namespace StarterKit.Project.EntityFrameworkCore.Seed.Security
{
    /// <summary>
    /// Cifra los datos sensibles existentes (previos a F1-04). SQL directo por lotes con paginación por Id.
    /// No se loguean valores.
    /// <para>
    /// Verificación de clave con un testigo propio: la primera vez guarda <c>Encrypt("viamatica-key-check")</c> en
    /// la tabla Settings (nombre <see cref="WitnessName"/>); en cada ejecución lo descifra y aborta con un mensaje
    /// claro si no verifica, para no mezclar datos cifrados con dos claves. Al crear el testigo hace UNA pasada
    /// completa (también filas con prefijo <c>enc:v1:</c>, que se pasan por <c>EncryptIfPlain</c>: las que no
    /// verifican con la clave se tratan como texto en claro y se cifran). Después sólo procesa filas sin prefijo.
    /// </para>
    /// <para>
    /// Sin transacción propia a propósito: cada UPDATE es atómico por fila y el proceso es reanudable. Si el
    /// contexto ya tiene una transacción, se une a ella. Si se interrumpe la pasada completa inicial, el testigo ya
    /// existe y las filas con prefijo falso pendientes no se reprocesan: ante una interrupción, borrar el testigo
    /// (<c>DELETE FROM "Settings" WHERE "Name" = 'Viamatica.EncryptionKeyCheck'</c>) y volver a ejecutar.
    /// </para>
    /// </summary>
    public class SensitiveDataEncryptionMigrator
    {
        public const string WitnessName = "Viamatica.EncryptionKeyCheck";
        private const string WitnessPlain = "viamatica-key-check";
        private const int BatchSize = 500;
        private const int SampleSize = 20;

        // (tabla, columnas). La PK de todas es "Id".
        private static readonly (string Table, string[] Columns)[] Targets =
        {
            ("Users", new[] { "EmailAddress", "NormalizedEmailAddress", "Identification" }),
            ("UserAccounts", new[] { "EmailAddress" }),
            ("UserLoginAttempts", new[] { "UserNameOrEmailAddress" }),
            ("Members", new[] { "Identification", "Email" }),
        };

        private readonly ProjectDbContext _context;

        public SensitiveDataEncryptionMigrator(ProjectDbContext context)
        {
            _context = context;
        }

        /// <param name="repairNormalizedEmails">
        /// Repara Users.NormalizedEmailAddress inconsistentes (recorre todos los usuarios). Se activa sólo cuando corre el Migrator.
        /// </param>
        /// <returns>Cantidad de filas actualizadas.</returns>
        public int Run(bool repairNormalizedEmails = false)
        {
            if (!_context.Database.IsNpgsql())
            {
                return 0;
            }

            var encryptor = FieldEncryptionProvider.Current;
            var connection = _context.Database.GetDbConnection();
            var openedHere = connection.State != ConnectionState.Open;
            if (openedHere)
            {
                connection.Open();
            }

            try
            {
                var transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

                // Precondición de EncryptIfPlain: la clave queda verificada con el testigo.
                var witnessCreated = EnsureKeyWitness(connection, transaction, encryptor);

                var total = 0;
                foreach (var (table, columns) in Targets)
                {
                    total += EncryptTable(connection, transaction, encryptor, table, columns, fullScan: witnessCreated);
                }

                if (repairNormalizedEmails)
                {
                    total += RepairUserNormalizedEmails(connection, transaction, encryptor);
                }

                return total;
            }
            finally
            {
                if (openedHere)
                {
                    connection.Close();
                }
            }
        }

        /// <returns>true si el testigo se creó en esta ejecución (primera vez).</returns>
        private static bool EnsureKeyWitness(DbConnection connection, DbTransaction transaction, IFieldEncryptor encryptor)
        {
            string stored;
            using (var select = connection.CreateCommand())
            {
                select.Transaction = transaction;
                select.CommandText = "SELECT \"Value\" FROM \"Settings\" WHERE \"Name\" = @name AND \"TenantId\" IS NULL AND \"UserId\" IS NULL LIMIT 1";
                AddParameter(select, "name", WitnessName);
                stored = select.ExecuteScalar() as string;
            }

            if (stored != null)
            {
                bool verified;
                try
                {
                    verified = encryptor.Decrypt(stored) == WitnessPlain;
                }
                catch (CryptographicException)
                {
                    verified = false;
                }

                if (!verified)
                {
                    throw new InvalidOperationException(
                        "La clave 'Encryption:Key' no es la que cifró los datos de esta base (falla el testigo de clave). " +
                        "Se aborta el seed para no mezclar datos cifrados con claves distintas. Use la clave original.");
                }

                return false;
            }

            // Sin testigo (primera ejecución): si ya hay valores cifrados de usuarios y NINGUNO verifica con esta
            // clave, no se establece el testigo para no "bendecir" una clave equivocada.
            if (!SampleLooksCompatible(connection, transaction, encryptor))
            {
                throw new InvalidOperationException(
                    "No se pudo establecer el testigo de clave: los datos cifrados existentes no verifican con 'Encryption:Key'. " +
                    "Use la clave original con la que se cifró esta base.");
            }

            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT INTO \"Settings\" (\"CreationTime\", \"Name\", \"Value\") VALUES ((now() AT TIME ZONE 'utc'), @name, @value)";
            AddParameter(insert, "name", WitnessName);
            AddParameter(insert, "value", encryptor.Encrypt(WitnessPlain));
            insert.ExecuteNonQuery();
            return true;
        }

        private static bool SampleLooksCompatible(DbConnection connection, DbTransaction transaction, IFieldEncryptor encryptor)
        {
            var seen = 0;
            foreach (var (table, column) in new[] { ("Users", "EmailAddress"), ("UserAccounts", "EmailAddress") })
            {
                using var select = connection.CreateCommand();
                select.Transaction = transaction;
                select.CommandText = $"SELECT \"{column}\" FROM \"{table}\" WHERE \"{column}\" LIKE @prefix ORDER BY \"Id\" LIMIT {SampleSize}";
                AddParameter(select, "prefix", FieldEncryptionConsts.Prefix + "%");
                using var reader = select.ExecuteReader();
                while (reader.Read())
                {
                    seen++;
                    try
                    {
                        encryptor.Decrypt(reader.GetString(0));
                        return true;
                    }
                    catch (CryptographicException)
                    {
                        // sigue buscando: puede ser un prefijo falso aislado
                    }
                }
            }

            return seen == 0;
        }

        private static int EncryptTable(DbConnection connection, DbTransaction transaction, IFieldEncryptor encryptor, string table, string[] columns, bool fullScan)
        {
            var prefixPattern = FieldEncryptionConsts.Prefix + "%";
            var filter = fullScan
                ? "TRUE"
                : string.Join(" OR ", Array.ConvertAll(columns, c => $"(\"{c}\" IS NOT NULL AND \"{c}\" <> '' AND \"{c}\" NOT LIKE @prefix)"));
            var selectSql = $"SELECT \"Id\", {string.Join(", ", Array.ConvertAll(columns, c => $"\"{c}\""))} FROM \"{table}\" WHERE \"Id\" > @last AND ({filter}) ORDER BY \"Id\" LIMIT {BatchSize}";
            var updateSql = $"UPDATE \"{table}\" SET {string.Join(", ", Array.ConvertAll(columns, c => $"\"{c}\" = @{c}"))} WHERE \"Id\" = @id";

            var updated = 0;
            long lastId = 0;
            while (true)
            {
                var rows = new List<(long Id, string[] Values)>();
                using (var select = connection.CreateCommand())
                {
                    select.Transaction = transaction;
                    select.CommandText = selectSql;
                    AddParameter(select, "last", lastId);
                    AddParameter(select, "prefix", prefixPattern);
                    using var reader = select.ExecuteReader();
                    while (reader.Read())
                    {
                        var values = new string[columns.Length];
                        for (var i = 0; i < columns.Length; i++)
                        {
                            values[i] = reader.IsDBNull(i + 1) ? null : reader.GetString(i + 1);
                        }

                        rows.Add((Convert.ToInt64(reader.GetValue(0)), values));
                    }
                }

                if (rows.Count == 0)
                {
                    return updated;
                }

                foreach (var (id, values) in rows)
                {
                    lastId = id;
                    var changed = false;
                    var newValues = new string[columns.Length];
                    for (var i = 0; i < columns.Length; i++)
                    {
                        newValues[i] = encryptor.EncryptIfPlain(values[i]);
                        changed |= newValues[i] != values[i];
                    }

                    if (!changed)
                    {
                        continue;
                    }

                    using var update = connection.CreateCommand();
                    update.Transaction = transaction;
                    update.CommandText = updateSql;
                    AddParameter(update, "id", id);
                    for (var i = 0; i < columns.Length; i++)
                    {
                        AddParameter(update, columns[i], newValues[i] ?? (object)DBNull.Value);
                    }

                    update.ExecuteNonQuery();
                    updated++;
                }
            }
        }

        /// <summary>
        /// ABP recalcula NormalizedEmailAddress = EmailAddress.ToUpperInvariant() al actualizar un usuario. Si un proceso
        /// sin cifrado (versión anterior) actualizó una fila ya cifrada, el normalizado quedó derivado del texto cifrado y
        /// el login por correo falla. Reescribe el normalizado esperado: Encrypt(Upper(Decrypt(EmailAddress))).
        /// Idempotente: sólo toca filas inconsistentes.
        /// </summary>
        private static int RepairUserNormalizedEmails(DbConnection connection, DbTransaction transaction, IFieldEncryptor encryptor)
        {
            var repaired = 0;
            long lastId = 0;
            while (true)
            {
                var rows = new List<(long Id, string Email, string Normalized)>();
                using (var select = connection.CreateCommand())
                {
                    select.Transaction = transaction;
                    select.CommandText = $"SELECT \"Id\", \"EmailAddress\", \"NormalizedEmailAddress\" FROM \"Users\" WHERE \"Id\" > @last ORDER BY \"Id\" LIMIT {BatchSize}";
                    AddParameter(select, "last", lastId);
                    using var reader = select.ExecuteReader();
                    while (reader.Read())
                    {
                        rows.Add((reader.GetInt64(0), reader.IsDBNull(1) ? null : reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2)));
                    }
                }

                if (rows.Count == 0)
                {
                    return repaired;
                }

                foreach (var (id, email, normalized) in rows)
                {
                    lastId = id;
                    if (string.IsNullOrEmpty(email))
                    {
                        continue;
                    }

                    string expected;
                    try
                    {
                        expected = encryptor.Encrypt(encryptor.Decrypt(email).ToUpperInvariant());
                    }
                    catch (CryptographicException)
                    {
                        // Fila ilegible (alterada): no se toca ni se aborta el seed.
                        continue;
                    }

                    if (expected == normalized)
                    {
                        continue;
                    }

                    using var update = connection.CreateCommand();
                    update.Transaction = transaction;
                    update.CommandText = "UPDATE \"Users\" SET \"NormalizedEmailAddress\" = @normalized WHERE \"Id\" = @id";
                    AddParameter(update, "normalized", expected);
                    AddParameter(update, "id", id);
                    update.ExecuteNonQuery();
                    repaired++;
                }
            }
        }

        private static void AddParameter(DbCommand command, string name, object value)
        {
            var p = command.CreateParameter();
            p.ParameterName = name;
            p.Value = value ?? DBNull.Value;
            command.Parameters.Add(p);
        }
    }
}
