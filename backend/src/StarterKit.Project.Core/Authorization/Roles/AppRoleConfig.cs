using Abp.MultiTenancy;
using Abp.Zero.Configuration;

namespace StarterKit.Project.Authorization.Roles
{
    public static class AppRoleConfig
    {
        public static void Configure(IRoleManagementConfig roleManagementConfig)
        {
            // Static host roles

            roleManagementConfig.StaticRoles.Add(
                new StaticRoleDefinition(
                    StaticRoleNames.Host.Admin,
                    MultiTenancySides.Host
                )
            );

            // Static tenant roles: no se eliminan ni se renombran. Sus permisos salen de RolePermissionMatrix,
            // que el seed sincroniza (RolePermissionSyncBuilder); no se conceden "todos por defecto".

            foreach (var roleName in StaticRoleNames.Tenants.All)
            {
                roleManagementConfig.StaticRoles.Add(
                    new StaticRoleDefinition(
                        roleName,
                        MultiTenancySides.Tenant
                    )
                );
            }
        }
    }
}
