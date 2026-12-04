using Abp.Authorization;
using Abp.Localization;

namespace StarterKit.Project.Authorization
{
    /// <summary>
    /// Árbol de permisos del sistema. El nombre para mostrar de cada nodo es la clave <c>Permission:{nombre sin "Pages."}</c>
    /// (p. ej. <c>Permission:Security.Users.Create</c>), en ambos XML de localización.
    /// </summary>
    public class ProjectAuthorizationProvider : AuthorizationProvider
    {
        private const string PagesPrefix = "Pages.";

        public override void SetPermissions(IPermissionDefinitionContext context)
        {
            Create(context, PermissionNames.Pages_Dashboard);

            var security = Create(context, PermissionNames.Pages_Security);
            Children(Child(security, PermissionNames.Pages_Security_Users),
                PermissionNames.Pages_Security_Users_Create,
                PermissionNames.Pages_Security_Users_Edit,
                PermissionNames.Pages_Security_Users_Delete,
                PermissionNames.Pages_Security_Users_Approve,
                PermissionNames.Pages_Security_Users_ChangeStatus,
                PermissionNames.Pages_Security_Users_Import);
            Child(security, PermissionNames.Pages_Security_Roles);
            Crud(security, PermissionNames.Pages_Security_UserStatuses);
            Crud(security, PermissionNames.Pages_Security_Menus);
            Children(Child(security, PermissionNames.Pages_Security_UserSessions),
                PermissionNames.Pages_Security_UserSessions_ChangeStatus);

            var attention = Create(context, PermissionNames.Pages_Attention);
            Children(Crud(attention, PermissionNames.Pages_Attention_FrontDesks),
                PermissionNames.Pages_Attention_FrontDesks_ChangeStatus);
            Crud(attention, PermissionNames.Pages_Attention_AttentionTypes);
            Crud(attention, PermissionNames.Pages_Attention_AttentionStatuses);
            Children(Child(attention, PermissionNames.Pages_Attention_DeskAssignments),
                PermissionNames.Pages_Attention_DeskAssignments_Create,
                PermissionNames.Pages_Attention_DeskAssignments_Delete);
            Children(Child(attention, PermissionNames.Pages_Attention_DeskSessions),
                PermissionNames.Pages_Attention_DeskSessions_ChangeStatus);
            Crud(attention, PermissionNames.Pages_Attention_Tickets);
            Children(Child(attention, PermissionNames.Pages_Attention_Attentions),
                PermissionNames.Pages_Attention_Attentions_Create,
                PermissionNames.Pages_Attention_Attentions_Edit);

            var members = Create(context, PermissionNames.Pages_Members);
            Children(Crud(members, PermissionNames.Pages_Members_Members),
                PermissionNames.Pages_Members_Members_ChangeStatus,
                PermissionNames.Pages_Members_Members_Import);

            var memberships = Create(context, PermissionNames.Pages_Memberships);
            Crud(memberships, PermissionNames.Pages_Memberships_Plans);
            Crud(memberships, PermissionNames.Pages_Memberships_Benefits);
            Crud(memberships, PermissionNames.Pages_Memberships_MembershipStatuses);
            Crud(memberships, PermissionNames.Pages_Memberships_PaymentMethods);
            Children(Child(memberships, PermissionNames.Pages_Memberships_Memberships),
                PermissionNames.Pages_Memberships_Memberships_Create,
                PermissionNames.Pages_Memberships_Memberships_Edit,
                PermissionNames.Pages_Memberships_Memberships_ChangeStatus);
            Children(Child(memberships, PermissionNames.Pages_Memberships_Payments),
                PermissionNames.Pages_Memberships_Payments_Create,
                PermissionNames.Pages_Memberships_Payments_Delete);
        }

        /// <summary>Clave de localización del nodo: <c>Permission:Security.Users</c>.</summary>
        public static string DisplayNameKey(string permissionName)
        {
            return "Permission:" + (permissionName.StartsWith(PagesPrefix) ? permissionName.Substring(PagesPrefix.Length) : permissionName);
        }

        private static Permission Create(IPermissionDefinitionContext context, string name)
        {
            return context.CreatePermission(name, L(DisplayNameKey(name)));
        }

        private static Permission Child(Permission parent, string name)
        {
            return parent.CreateChildPermission(name, L(DisplayNameKey(name)));
        }

        private static Permission Children(Permission parent, params string[] names)
        {
            foreach (var name in names)
            {
                Child(parent, name);
            }

            return parent;
        }

        /// <summary>Recurso con hijos <c>.Create</c>, <c>.Edit</c> y <c>.Delete</c>.</summary>
        private static Permission Crud(Permission parent, string name)
        {
            return Children(Child(parent, name), name + ".Create", name + ".Edit", name + ".Delete");
        }

        private static ILocalizableString L(string name)
        {
            return new LocalizableString(name, ProjectConsts.LocalizationSourceName);
        }
    }
}
