using System;
using System.Threading.Tasks;
using Abp.Dependency;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Shared.Data;

namespace StarterKit.Project.EntityFrameworkCore.Queries
{
    /// <summary><see cref="IDeskSessionMaintenance"/> sobre <c>CALL sp_close_stale_desk_sessions</c>.</summary>
    public class SqlDeskSessionMaintenance : IDeskSessionMaintenance, ITransientDependency
    {
        private readonly IStoredProcedureExecutor _executor;

        public SqlDeskSessionMaintenance(IStoredProcedureExecutor executor)
        {
            _executor = executor;
        }

        public Task CloseStaleAsync(int maxIdleMinutes)
        {
            if (maxIdleMinutes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxIdleMinutes));
            }

            return _executor.ExecuteProcedureAsync(
                StoredProcedureNames.CloseStaleDeskSessions,
                new DbParam("p_max_idle_minutes", maxIdleMinutes));
        }
    }
}
