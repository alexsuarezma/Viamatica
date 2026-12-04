using System;
using System.Linq;
using System.Threading.Tasks;
using Abp.Dependency;
using StarterKit.Project.App.Security.Welcome;
using StarterKit.Project.App.Shared.Data;

namespace StarterKit.Project.EntityFrameworkCore.Queries
{
    /// <summary><see cref="IWelcomeQueries"/> sobre <c>fn_welcome_summary</c>.</summary>
    public class SqlWelcomeQueries : IWelcomeQueries, ITransientDependency
    {
        private readonly IStoredProcedureExecutor _executor;

        public SqlWelcomeQueries(IStoredProcedureExecutor executor)
        {
            _executor = executor;
        }

        public async Task<WelcomeSummaryRow> GetSummaryAsync(long userId, DateOnly businessDate)
        {
            var rows = await _executor.QueryAsync<WelcomeSummaryRow>(
                StoredProcedureNames.WelcomeSummary,
                new DbParam("p_user_id", userId),
                new DbParam("p_business_date", businessDate));

            return rows.FirstOrDefault();
        }
    }
}
