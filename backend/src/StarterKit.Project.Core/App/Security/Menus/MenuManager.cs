using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Security.Menus
{
    /// <summary>Árbol de menú sin ciclos y asignación de ítems a roles (reemplaza el conjunto completo).</summary>
    public class MenuManager : ProjectDomainServiceBase
    {
        private readonly IRepository<Menu> _menuRepository;
        private readonly IRepository<RoleMenu> _roleMenuRepository;

        public MenuManager(IRepository<Menu> menuRepository, IRepository<RoleMenu> roleMenuRepository)
        {
            _menuRepository = menuRepository;
            _roleMenuRepository = roleMenuRepository;
        }

        public virtual async Task<Menu> CreateAsync(string name, string route, string icon, string permissionName, int? parentId, int order)
        {
            if (parentId.HasValue)
            {
                await _menuRepository.GetAsync(parentId.Value);
            }

            var menu = Menu.Create(name, route, icon, permissionName, parentId, order);
            await _menuRepository.InsertAsync(menu);
            return menu;
        }

        /// <summary>Lanza <c>MenuParentInvalid</c> si el nuevo padre es el propio menú o uno de sus descendientes.</summary>
        public virtual async Task<Menu> UpdateAsync(int menuId, string name, string route, string icon, string permissionName, int? parentId, int order)
        {
            var menu = await _menuRepository.GetAsync(menuId);
            menu.Update(name, route, icon, permissionName, order);
            await EnsureValidParentAsync(menuId, parentId);
            menu.MoveTo(parentId);
            return menu;
        }

        /// <summary>Deja al rol exactamente con <paramref name="menuIds"/>: agrega los que faltan y quita (borrado lógico) los que sobran.</summary>
        public virtual async Task SetRoleMenusAsync(int roleId, IEnumerable<int> menuIds)
        {
            var wanted = menuIds.Distinct().ToHashSet();
            var current = await _roleMenuRepository.GetAllListAsync(rm => rm.RoleId == roleId);

            foreach (var roleMenu in current.Where(rm => !wanted.Contains(rm.MenuId)))
            {
                await _roleMenuRepository.DeleteAsync(roleMenu);
            }

            var existing = current.Select(rm => rm.MenuId).ToHashSet();
            foreach (var menuId in wanted.Where(id => !existing.Contains(id)))
            {
                await _menuRepository.GetAsync(menuId);
                await _roleMenuRepository.InsertAsync(RoleMenu.Create(roleId, menuId));
            }
        }

        private async Task EnsureValidParentAsync(int menuId, int? parentId)
        {
            var visited = new HashSet<int>();
            var cursor = parentId;
            while (cursor.HasValue)
            {
                if (cursor.Value == menuId || !visited.Add(cursor.Value))
                {
                    throw new BusinessRuleException("MenuParentInvalid");
                }

                var parent = await _menuRepository.GetAsync(cursor.Value);
                cursor = parent.ParentId;
            }
        }
    }
}
