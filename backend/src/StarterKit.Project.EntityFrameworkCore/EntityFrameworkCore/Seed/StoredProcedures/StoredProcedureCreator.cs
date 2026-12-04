using System;
using System.Linq;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace StarterKit.Project.EntityFrameworkCore.Seed.StoredProcedures
{
    /// <summary>
    /// Despliega los scripts de backend/db/StoreProcedure (embebidos en este ensamblado) en orden por nombre.
    /// Usa NpgsqlCommand crudo (ExecuteSqlRaw rompería las llaves de plpgsql) y sólo corre con Npgsql
    /// (las pruebas con InMemory lo omiten). Los scripts son idempotentes (CREATE OR REPLACE).
    /// </summary>
    public class StoredProcedureCreator
    {
        private const string ResourceMarker = ".Db.StoreProcedure.";

        private readonly ProjectDbContext _context;

        public StoredProcedureCreator(ProjectDbContext context)
        {
            _context = context;
        }

        public void Create()
        {
            if (!_context.Database.IsNpgsql())
            {
                return;
            }

            var assembly = typeof(StoredProcedureCreator).Assembly;
            var resources = assembly.GetManifestResourceNames()
                .Where(n => n.Contains(ResourceMarker, StringComparison.Ordinal) && n.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToList();

            if (resources.Count == 0)
            {
                return;
            }

            var connection = (NpgsqlConnection)_context.Database.GetDbConnection();
            var openedHere = connection.State != System.Data.ConnectionState.Open;
            if (openedHere)
            {
                connection.Open();
            }

            try
            {
                var transaction = _context.Database.CurrentTransaction?.GetDbTransaction() as NpgsqlTransaction;

                foreach (var resource in resources)
                {
                    string sql;
                    using (var stream = assembly.GetManifestResourceStream(resource))
                    using (var reader = new System.IO.StreamReader(stream!))
                    {
                        sql = reader.ReadToEnd();
                    }

                    using var command = new NpgsqlCommand(sql, connection, transaction);
                    command.ExecuteNonQuery();
                }
            }
            finally
            {
                if (openedHere)
                {
                    connection.Close();
                }
            }
        }
    }
}
