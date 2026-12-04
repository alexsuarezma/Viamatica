using System;
using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Security.Menus
{
    /// <summary>
    /// Ítem del menú lateral (árbol por <see cref="ParentId"/>). <see cref="Name"/> es una clave de localización.
    /// Que el árbol no tenga ciclos lo valida <c>MenuManager</c>, porque necesita consultar los descendientes.
    /// </summary>
    public class Menu : FullAuditedEntity<int>
    {
        public const int MaxNameLength = 100;
        public const int MaxRouteLength = 200;
        public const int MaxIconLength = 50;
        public const int MaxPermissionNameLength = 128;

        public string Name { get; private set; }

        /// <summary>Ruta del front (<c>/app/...</c>). Vacía en los nodos de agrupación.</summary>
        public string Route { get; private set; }

        /// <summary>Clase Keenicons (<c>ki-outline ki-home</c>).</summary>
        public string Icon { get; private set; }

        /// <summary>Permiso opcional: el menú se filtra por rol y además por permiso.</summary>
        public string PermissionName { get; private set; }

        public int? ParentId { get; private set; }

        public int Order { get; private set; }

        public bool IsActive { get; private set; }

        protected Menu()
        {
        }

        public static Menu Create(string name, string route, string icon, string permissionName, int? parentId, int order)
        {
            var menu = new Menu { IsActive = true };
            menu.Update(name, route, icon, permissionName, order);
            menu.MoveTo(parentId);
            return menu;
        }

        public void Update(string name, string route, string icon, string permissionName, int order)
        {
            Name = DomainGuard.RequiredText(name, nameof(name), MaxNameLength);
            Route = DomainGuard.OptionalText(route, nameof(route), MaxRouteLength);
            Icon = DomainGuard.OptionalText(icon, nameof(icon), MaxIconLength);
            PermissionName = DomainGuard.OptionalText(permissionName, nameof(permissionName), MaxPermissionNameLength);
            Order = order;
        }

        /// <summary>Cambia el padre. El manager verifica antes que el nuevo padre no sea un descendiente.</summary>
        public void MoveTo(int? parentId)
        {
            if (parentId.HasValue && !IsTransient() && parentId.Value == Id)
            {
                throw new BusinessRuleException("MenuParentInvalid");
            }

            if (parentId.HasValue && parentId.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(parentId));
            }

            ParentId = parentId;
        }

        public void Activate() => IsActive = true;

        public void Deactivate() => IsActive = false;
    }
}
