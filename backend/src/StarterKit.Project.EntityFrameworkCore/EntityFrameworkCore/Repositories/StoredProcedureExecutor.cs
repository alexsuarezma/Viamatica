using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using StarterKit.Project.App.Shared.Data;

namespace StarterKit.Project.EntityFrameworkCore.Repositories
{
    /// <summary>
    /// Ejecuta funciones (<c>SELECT * FROM fn(p_x =&gt; @p_x)</c>) y procedimientos (<c>CALL sp(...)</c>) en la
    /// conexión y transacción de la unidad de trabajo actual. Nunca usa <c>CommandType.StoredProcedure</c>
    /// (Npgsql 8 lo convierte en CALL y falla con funciones). Ver ADR-004.
    /// </summary>
    public class StoredProcedureExecutor : IStoredProcedureExecutor, ITransientDependency
    {
        private static readonly Regex RoutineNameRegex = new("^[a-z_][a-z0-9_]*$", RegexOptions.Compiled);
        private static readonly Regex ParameterNameRegex = new("^[a-z_][a-z0-9_]*$", RegexOptions.Compiled);

        private readonly IDbContextProvider<ProjectDbContext> _dbContextProvider;
        private readonly StoredProcedureOptions _options;

        public StoredProcedureExecutor(IDbContextProvider<ProjectDbContext> dbContextProvider, StoredProcedureOptions options)
        {
            _dbContextProvider = dbContextProvider;
            _options = options;
        }

        public Task<IReadOnlyList<T>> QueryAsync<T>(string functionName, params DbParam[] parameters) where T : new() =>
            RunAsync(BuildSelect(functionName, parameters), parameters, async reader =>
            {
                var list = new List<T>();
                while (await reader.ReadAsync())
                {
                    list.Add(SqlRowMapper.MapRow<T>(reader));
                }

                return (IReadOnlyList<T>)list;
            });

        public Task<T> ScalarAsync<T>(string functionName, params DbParam[] parameters) =>
            RunAsync(BuildSelect(functionName, parameters), parameters, async reader =>
                await reader.ReadAsync() && !await reader.IsDBNullAsync(0)
                    ? SqlRowMapper.ConvertTo<T>(reader.GetValue(0))
                    : default);

        public Task<IReadOnlyList<IDictionary<string, object>>> QueryTableAsync(string functionName, params DbParam[] parameters) =>
            RunAsync(BuildSelect(functionName, parameters), parameters, async reader =>
            {
                var rows = new List<IDictionary<string, object>>();
                while (await reader.ReadAsync())
                {
                    rows.Add(SqlRowMapper.MapRowToDictionary(reader));
                }

                return (IReadOnlyList<IDictionary<string, object>>)rows;
            });

        public Task ExecuteProcedureAsync(string procedureName, params DbParam[] parameters) =>
            RunNonQueryAsync(BuildCall("CALL", procedureName, parameters), parameters);

        private static string BuildSelect(string functionName, DbParam[] parameters) =>
            $"SELECT * FROM {BuildInvocation(functionName, parameters)}";

        private static string BuildCall(string keyword, string procedureName, DbParam[] parameters) =>
            $"{keyword} {BuildInvocation(procedureName, parameters)}";

        private static string BuildInvocation(string routineName, DbParam[] parameters)
        {
            if (routineName == null || !RoutineNameRegex.IsMatch(routineName))
            {
                throw new ArgumentException("Nombre de función o procedimiento inválido.", nameof(routineName));
            }

            foreach (var p in parameters)
            {
                if (p.Name == null || !ParameterNameRegex.IsMatch(p.Name))
                {
                    throw new ArgumentException("Nombre de parámetro inválido.", nameof(parameters));
                }
            }

            return $"{routineName}({string.Join(", ", parameters.Select(p => $"{p.Name} => @{p.Name}"))})";
        }

        private async Task<TResult> RunAsync<TResult>(string sql, DbParam[] parameters, Func<DbDataReader, Task<TResult>> read)
        {
            return await WithCommandAsync(sql, parameters, async command =>
            {
                await using var reader = await command.ExecuteReaderAsync();
                return await read(reader);
            });
        }

        private Task RunNonQueryAsync(string sql, DbParam[] parameters) =>
            WithCommandAsync(sql, parameters, async command =>
            {
                await command.ExecuteNonQueryAsync();
                return true;
            });

        private async Task<TResult> WithCommandAsync<TResult>(string sql, DbParam[] parameters, Func<DbCommand, Task<TResult>> execute)
        {
            var context = await _dbContextProvider.GetDbContextAsync();
            var connection = context.Database.GetDbConnection();
            var openedHere = connection.State != ConnectionState.Open;

            if (openedHere)
            {
                await connection.OpenAsync();
            }

            try
            {
                await using var command = connection.CreateCommand();
                command.CommandType = CommandType.Text; // nunca StoredProcedure
                command.CommandText = sql;
                command.CommandTimeout = _options.CommandTimeoutSeconds;
                command.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();

                foreach (var p in parameters)
                {
                    var dbParameter = command.CreateParameter();
                    dbParameter.ParameterName = p.Name;
                    dbParameter.Value = p.Value ?? DBNull.Value;
                    if (p.DbType.HasValue)
                    {
                        dbParameter.DbType = p.DbType.Value;
                    }

                    command.Parameters.Add(dbParameter);
                }

                return await execute(command);
            }
            finally
            {
                if (openedHere)
                {
                    await connection.CloseAsync();
                }
            }
        }
    }
}
