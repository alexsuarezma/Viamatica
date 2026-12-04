using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Abp.Runtime.Session;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Security.Menus.Dto;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Security.Menus
{
    /// <summary>Menú lateral desde la BD (por rol con <c>fn_menu_by_user</c> y además por permiso) y su mantenimiento.</summary>
    [AbpAuthorize]
    public class MenuAppService : ProjectAppServiceBase, IMenuAppService
    {
        private readonly IRepository<Menu> _menuRepository;
        private readonly IRepository<RoleMenu> _roleMenuRepository;
        private readonly IMenuQueries _menuQueries;
        private readonly MenuManager _menuManager;

        public MenuAppService(
            IRepository<Menu> menuRepository,
            IRepository<RoleMenu> roleMenuRepository,
            IMenuQueries menuQueries,
            MenuManager menuManager)
        {
            _menuRepository = menuRepository;
            _roleMenuRepository = roleMenuRepository;
            _menuQueries = menuQueries;
            _menuManager = menuManager;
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

        [AbpAuthorize(PermissionNames.Pages_Security_Menus)]
        public async Task<PagedResultDto<MenuDto>> GetAll(GetMenusInput input)
        {
            var query = _menuRepository.GetAll()
                .WhereIf(input.ParentId.HasValue, m => m.ParentId == input.ParentId)
                .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), m => m.Name.ToLower().Contains(input.Filter.Trim().ToLower()));
            var total = await query.CountAsync();
            var menus = await query.OrderBy(m => m.ParentId).ThenBy(m => m.Order).PageBy(input).ToListAsync();
            var parents = await _menuRepository.GetAll().ToDictionaryAsync(m => m.Id, m => m.Name);
            return new PagedResultDto<MenuDto>(total, menus.Select(m => ToDto(m, parents)).ToList());
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Menus)]
        public async Task<CreateOrEditMenuDto> GetForEdit(EntityDto<int> input)
        {
            var menu = await _menuRepository.GetAsync(input.Id);
            return new CreateOrEditMenuDto
            {
                Id = menu.Id,
                Name = menu.Name,
                Route = menu.Route,
                Icon = menu.Icon,
                PermissionName = menu.PermissionName,
                ParentId = menu.ParentId,
                Order = menu.Order,
                IsActive = menu.IsActive
            };
        }

        public async Task<MenuDto> CreateOrEdit(CreateOrEditMenuDto input)
        {
            Menu menu;
            if (input.Id.HasValue)
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Security_Menus_Edit);
                menu = await _menuManager.UpdateAsync(input.Id.Value, input.Name, input.Route, input.Icon, input.PermissionName, input.ParentId, input.Order);
            }
            else
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Security_Menus_Create);
                menu = await _menuManager.CreateAsync(input.Name, input.Route, input.Icon, input.PermissionName, input.ParentId, input.Order);
            }

            if (input.IsActive)
            {
                menu.Activate();
            }
            else
            {
                menu.Deactivate();
            }

            await CurrentUnitOfWork.SaveChangesAsync();
            var parents = await _menuRepository.GetAll().ToDictionaryAsync(m => m.Id, m => m.Name);
            return ToDto(menu, parents);
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Menus_Delete)]
        public async Task Delete(EntityDto<int> input)
        {
            await _menuRepository.DeleteAsync(input.Id);
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Menus)]
        public async Task<RoleMenusDto> GetRoleMenus(EntityDto<int> input)
        {
            var ids = await _roleMenuRepository.GetAll().Where(rm => rm.RoleId == input.Id).Select(rm => rm.MenuId).ToListAsync();
            return new RoleMenusDto { RoleId = input.Id, MenuIds = ids };
        }

        [AbpAuthorize(PermissionNames.Pages_Security_Menus_Edit)]
        public async Task SetRoleMenus(SetRoleMenusInput input)
        {
            await _menuManager.SetRoleMenusAsync(input.RoleId, input.MenuIds);
        }

        private MenuDto ToDto(Menu menu, IReadOnlyDictionary<int, string> parentNames) => new()
        {
            Id = menu.Id,
            Name = menu.Name,
            DisplayName = L(menu.Name),
            Route = menu.Route,
            Icon = menu.Icon,
            PermissionName = menu.PermissionName,
            ParentId = menu.ParentId,
            ParentName = menu.ParentId.HasValue && parentNames.TryGetValue(menu.ParentId.Value, out var parent) ? L(parent) : null,
            Order = menu.Order,
            IsActive = menu.IsActive
        };
    }
}
