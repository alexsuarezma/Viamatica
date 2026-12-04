using System.Collections.Generic;
using System.Threading.Tasks;
using StarterKit.Project.App.Security.Menus;

namespace StarterKit.Project.Tests.Fakes
{
    /// <summary>Sustituye a <c>SqlMenuQueries</c>: devuelve las filas configuradas por usuario (vacío por defecto).</summary>
    public class FakeMenuQueries : IMenuQueries
    {
        private readonly Dictionary<long, List<MenuItemRow>> _byUser = new();

        public void SetForUser(long userId, params MenuItemRow[] rows) => _byUser[userId] = new List<MenuItemRow>(rows);

        public Task<IReadOnlyList<MenuItemRow>> GetByUserAsync(long userId) =>
            Task.FromResult<IReadOnlyList<MenuItemRow>>(
                _byUser.TryGetValue(userId, out var rows) ? rows : new List<MenuItemRow>());
    }
}
