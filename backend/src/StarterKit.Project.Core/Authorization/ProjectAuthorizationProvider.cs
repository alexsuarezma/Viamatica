using Abp.Authorization;
using Abp.Localization;

namespace StarterKit.Project.Authorization
{
    public class ProjectAuthorizationProvider : AuthorizationProvider
    {
        public override void SetPermissions(IPermissionDefinitionContext context)
        {
            context.CreatePermission(PermissionNames.Pages_Users, L("Users"));
            context.CreatePermission(PermissionNames.Pages_Users_Activation, L("UsersActivation"));
            context.CreatePermission(PermissionNames.Pages_Roles, L("Roles"));

            var userSessions = context.CreatePermission(PermissionNames.Pages_Security_UserSessions, L("Permission:UserSessions"));
            userSessions.CreateChildPermission(PermissionNames.Pages_Security_UserSessions_ChangeStatus, L("Permission:UserSessions.ChangeStatus"));
        }

        private static ILocalizableString L(string name)
        {
            return new LocalizableString(name, ProjectConsts.LocalizationSourceName);
        }
    }
}
