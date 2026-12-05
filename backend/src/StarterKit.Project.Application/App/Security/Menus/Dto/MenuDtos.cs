using System.Collections.Generic;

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
}
