using System;
using System.Collections.Generic;
using System.Linq;
using StarterKit.Project.Authorization.Roles;
using P = StarterKit.Project.Authorization.PermissionNames;

namespace StarterKit.Project.Authorization
{
    /// <summary>
    /// Permisos de cada rol estático (contrato de API §8). <c>RolePermissionSyncBuilder</c> la aplica en cada seed:
    /// concede lo que falta y quita lo que sobra, así que un cambio manual a un rol estático se sobrescribe (S-19).
    /// El Admin no tiene procesos de atención ni socios ("SOLO ASESOR", S-08): sólo datos maestros.
    /// </summary>
    public static class RolePermissionMatrix
    {
        private static readonly IReadOnlyDictionary<string, IReadOnlyCollection<string>> Grants =
            new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.Ordinal)
            {
                [StaticRoleNames.Tenants.Admin] = Set(
                    P.Pages_Dashboard,
                    P.Pages_Security,
                    P.Pages_Security_Users,
                    P.Pages_Security_Users_Create,
                    P.Pages_Security_Users_Edit,
                    P.Pages_Security_Users_Delete,
                    P.Pages_Security_Users_Approve,
                    P.Pages_Security_Users_ChangeStatus,
                    P.Pages_Security_Users_Import,
                    P.Pages_Security_Roles,
                    Crud(P.Pages_Security_UserStatuses),
                    Crud(P.Pages_Security_Menus),
                    P.Pages_Security_UserSessions,
                    P.Pages_Security_UserSessions_ChangeStatus,
                    P.Pages_Attention,
                    Crud(P.Pages_Attention_FrontDesks),
                    P.Pages_Attention_FrontDesks_ChangeStatus,
                    Crud(P.Pages_Attention_AttentionTypes),
                    Crud(P.Pages_Attention_AttentionStatuses),
                    P.Pages_Memberships,
                    Crud(P.Pages_Memberships_Plans),
                    Crud(P.Pages_Memberships_Benefits),
                    Crud(P.Pages_Memberships_MembershipStatuses),
                    Crud(P.Pages_Memberships_PaymentMethods)),

                [StaticRoleNames.Tenants.Supervisor] = Set(
                    P.Pages_Security,
                    P.Pages_Security_Users,
                    P.Pages_Security_Users_Create,
                    P.Pages_Security_Users_Import,
                    P.Pages_Attention,
                    P.Pages_Attention_DeskAssignments,
                    P.Pages_Attention_DeskAssignments_Create,
                    P.Pages_Attention_DeskAssignments_Delete,
                    P.Pages_Attention_DeskSessions,
                    P.Pages_Attention_DeskSessions_ChangeStatus,
                    Crud(P.Pages_Attention_Tickets)),

                [StaticRoleNames.Tenants.Advisor] = Set(
                    P.Pages_Attention,
                    P.Pages_Attention_DeskSessions,
                    P.Pages_Attention_Attentions,
                    P.Pages_Attention_Attentions_Create,
                    P.Pages_Attention_Attentions_Edit,
                    P.Pages_Members,
                    Crud(P.Pages_Members_Members),
                    P.Pages_Members_Members_ChangeStatus,
                    P.Pages_Members_Members_Import,
                    P.Pages_Memberships,
                    P.Pages_Memberships_Memberships,
                    P.Pages_Memberships_Memberships_Create,
                    P.Pages_Memberships_Memberships_Edit,
                    P.Pages_Memberships_Memberships_ChangeStatus,
                    P.Pages_Memberships_Payments,
                    P.Pages_Memberships_Payments_Create,
                    P.Pages_Memberships_Payments_Delete)
            };

        public static IReadOnlyCollection<string> RoleNames => Grants.Keys.ToArray();

        /// <summary>Permisos concedidos a un rol estático; vacío si el rol no está en la matriz.</summary>
        public static IReadOnlyCollection<string> GetGrantedPermissions(string roleName)
        {
            return roleName != null && Grants.TryGetValue(roleName, out var permissions)
                ? permissions
                : Array.Empty<string>();
        }

        public static bool IsGranted(string roleName, string permissionName)
        {
            return GetGrantedPermissions(roleName).Contains(permissionName);
        }

        private static string[] Crud(string name)
        {
            return new[] { name, name + ".Create", name + ".Edit", name + ".Delete" };
        }

        private static IReadOnlyCollection<string> Set(params object[] items)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                switch (item)
                {
                    case string name:
                        set.Add(name);
                        break;
                    case IEnumerable<string> names:
                        set.UnionWith(names);
                        break;
                    default:
                        throw new ArgumentException("Elemento de matriz inválido.", nameof(items));
                }
            }

            return set;
        }
    }
}
