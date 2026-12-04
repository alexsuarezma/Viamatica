using System;
using Abp.Domain.Entities.Auditing;

namespace StarterKit.Project.App.Security.Menus
{
    /// <summary>Ítem de menú visible para un rol. Único por (RoleId, MenuId) entre no eliminados.</summary>
    public class RoleMenu : FullAuditedEntity<int>
    {
        public int RoleId { get; private set; }

        public int MenuId { get; private set; }

        protected RoleMenu()
        {
        }

        public static RoleMenu Create(int roleId, int menuId)
        {
            if (roleId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(roleId));
            }

            if (menuId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(menuId));
            }

            return new RoleMenu { RoleId = roleId, MenuId = menuId };
        }
    }
}
