using Abp.Authorization;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.Authorization
{
    public class PermissionChecker : PermissionChecker<Role, User>
    {
        public PermissionChecker(UserManager userManager)
            : base(userManager)
        {
        }
    }
}
