using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Runtime.Session;
using StarterKit.Project.App.Security.Menus.Dto;

namespace StarterKit.Project.App.Security.Menus
{
    /// <summary>Menú lateral desde la BD: por rol con <c>fn_menu_by_user</c> y además por permiso. Los ítems salen sólo del seed.</summary>
    [AbpAuthorize]
    public class MenuAppService : ProjectAppServiceBase, IMenuAppService
    {
        private readonly IMenuQueries _menuQueries;

        public MenuAppService(IMenuQueries menuQueries)
        {
            _menuQueries = menuQueries;
        }

        /// <summary>Árbol del usuario actual. Un ítem con permiso no concedido se oculta (doble filtro, REQ-B26).</summary>
        public async Task<ListResultDto<MenuItemDto>> GetMyMenu()
        {
            var rows = await _menuQueries.GetByUserAsync(AbpSession.GetUserId());
            var visible = new List<MenuItemDto>();
            foreach (var row in rows)
            {
                if (!string.IsNullOrEmpty(row.PermissionName) && !await PermissionChecker.IsGrantedAsync(row.PermissionName))
                {
                    continue;
                }

                visible.Add(new MenuItemDto
                {
                    Id = row.Id,
                    ParentId = row.ParentId,
                    Name = row.Name,
                    DisplayName = L(row.Name),
                    Route = row.Route,
                    Icon = row.Icon,
                    PermissionName = row.PermissionName,
                    Order = row.SortOrder
                });
            }

            var byId = visible.ToDictionary(m => m.Id);
            var roots = new List<MenuItemDto>();
            foreach (var item in visible.OrderBy(m => m.Order))
            {
                if (item.ParentId.HasValue && byId.TryGetValue(item.ParentId.Value, out var parent))
                {
                    parent.Children.Add(item);
                }
                else if (!item.ParentId.HasValue)
                {
                    roots.Add(item);
                }
            }

            // Grupos sin hijos visibles (y sin ruta propia) no se muestran.
            roots.RemoveAll(r => string.IsNullOrEmpty(r.Route) && r.Children.Count == 0);
            return new ListResultDto<MenuItemDto>(roots);
        }
    }
}
