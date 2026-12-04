namespace StarterKit.Project.App.Security.Menus
{
    /// <summary>Fila de <c>fn_menu_by_user</c>. <see cref="Name"/> es la clave de localización (<c>Menu.*</c>).</summary>
    public class MenuItemRow
    {
        public int Id { get; set; }

        public int? ParentId { get; set; }

        public string Name { get; set; }

        public string Route { get; set; }

        public string Icon { get; set; }

        public string PermissionName { get; set; }

        public int SortOrder { get; set; }
    }
}
