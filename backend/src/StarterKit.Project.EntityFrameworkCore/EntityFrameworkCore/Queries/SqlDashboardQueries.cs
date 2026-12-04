using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Abp.Dependency;
using StarterKit.Project.App.Dashboard;
using StarterKit.Project.App.Shared.Data;

namespace StarterKit.Project.EntityFrameworkCore.Queries
{
    /// <summary><see cref="IDashboardQueries"/> sobre <c>fn_dashboard_user/desk/staff_indicators</c>.</summary>
    public class SqlDashboardQueries : IDashboardQueries, ITransientDependency
    {
        private readonly IStoredProcedureExecutor _executor;

        public SqlDashboardQueries(IStoredProcedureExecutor executor)
        {
            _executor = executor;
        }

        public Task<IReadOnlyList<UserIndicatorRow>> GetUserIndicatorsAsync(DateTime utcNow) =>
            _executor.QueryAsync<UserIndicatorRow>(
                StoredProcedureNames.DashboardUserIndicators,
                // timestamp without time zone: las columnas guardan UTC con Kind sin especificar.
                new DbParam("p_now", DateTime.SpecifyKind(utcNow, DateTimeKind.Unspecified), DbType.DateTime));

        public Task<IReadOnlyList<DeskIndicatorRow>> GetDeskIndicatorsAsync(DateOnly from, DateOnly to) =>
            _executor.QueryAsync<DeskIndicatorRow>(
                StoredProcedureNames.DashboardDeskIndicators,
                new DbParam("p_from", from),
                new DbParam("p_to", to));

        public Task<IReadOnlyList<StaffIndicatorRow>> GetStaffIndicatorsAsync(DateOnly from, DateOnly to) =>
            _executor.QueryAsync<StaffIndicatorRow>(
                StoredProcedureNames.DashboardStaffIndicators,
                new DbParam("p_from", from),
                new DbParam("p_to", to));
    }
}
