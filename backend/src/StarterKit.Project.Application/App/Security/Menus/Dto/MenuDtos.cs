using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Security.Menus;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Security.Menus.Dto
{
    public class MenuItemDto
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string Route { get; set; }
        public string Icon { get; set; }
        public string PermissionName { get; set; }
        public int Order { get; set; }
        public List<MenuItemDto> Children { get; set; } = new();
    }

    public class GetMenusInput : PagedFilterInput
    {
        public int? ParentId { get; set; }
    }

    public class MenuDto : EntityDto<int>
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string Route { get; set; }
        public string Icon { get; set; }
        public string PermissionName { get; set; }
        public int? ParentId { get; set; }
        public string ParentName { get; set; }
        public int Order { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateOrEditMenuDto : EntityDto<int?>
    {
        [Required]
        [StringLength(Menu.MaxNameLength)]
        public string Name { get; set; }

        [StringLength(Menu.MaxRouteLength)]
        public string Route { get; set; }

        [StringLength(Menu.MaxIconLength)]
        public string Icon { get; set; }

        [StringLength(Menu.MaxPermissionNameLength)]
        public string PermissionName { get; set; }

        public int? ParentId { get; set; }
        public int Order { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class RoleMenusDto
    {
        public int RoleId { get; set; }
        public List<int> MenuIds { get; set; } = new();
    }

    public class SetRoleMenusInput
    {
        public int RoleId { get; set; }

        [Required]
        public List<int> MenuIds { get; set; } = new();
    }
}
