using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace StarterKit.Project.EntityFrameworkCore.Seed.Security
{
    /// <summary>
    /// Vacía <c>AuditLogs.Parameters</c> de los métodos que recibían correo o contraseñas y que quedaron registrados
    /// antes de marcar sus DTO con <c>[DisableAuditing]</c> (Authenticate, ChangePassword, ResetPassword y el
    /// Create/Update de usuarios). Idempotente: sólo toca filas con parámetros no vacíos.
    /// </summary>
    public class AuditLogSanitizer
    {
        private const string Sql =
            "UPDATE \"AuditLogs\" SET \"Parameters\" = '{}' " +
            "WHERE \"Parameters\" IS NOT NULL AND \"Parameters\" <> '{}' AND (" +
            "(\"ServiceName\" LIKE '%TokenAuthController' AND \"MethodName\" = 'Authenticate') OR " +
            "(\"ServiceName\" LIKE '%UserAppService' AND \"MethodName\" IN ('ChangePassword', 'ResetPassword', 'Create', 'CreateAsync', 'Update', 'UpdateAsync')))";

        private readonly ProjectDbContext _context;

        public AuditLogSanitizer(ProjectDbContext context)
        {
            _context = context;
        }

        /// <returns>Filas saneadas.</returns>
        public int Run()
        {
            if (!_context.Database.IsNpgsql())
            {
                return 0;
            }

            var connection = _context.Database.GetDbConnection();
            var openedHere = connection.State != ConnectionState.Open;
            if (openedHere)
            {
                connection.Open();
            }

            try
            {
                using var command = connection.CreateCommand();
                command.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                command.CommandText = Sql;
                return command.ExecuteNonQuery();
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
