using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Dependency;
using StarterKit.Project.App.Security.Menus;
using StarterKit.Project.App.Shared.Data;

namespace StarterKit.Project.EntityFrameworkCore.Queries
{
    /// <summary><see cref="IMenuQueries"/> sobre <c>fn_menu_by_user</c>.</summary>
    public class SqlMenuQueries : IMenuQueries, ITransientDependency
    {
        private readonly IStoredProcedureExecutor _executor;

        public SqlMenuQueries(IStoredProcedureExecutor executor)
        {
            _executor = executor;
        }

        public Task<IReadOnlyList<MenuItemRow>> GetByUserAsync(long userId) =>
            _executor.QueryAsync<MenuItemRow>(
                StoredProcedureNames.MenuByUser,
                new DbParam("p_user_id", userId));
    }
}
