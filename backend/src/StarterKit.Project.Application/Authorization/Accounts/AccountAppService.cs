using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.Authorization.Accounts
{
    public class AccountAppService : ProjectAppServiceBase, IAccountAppService
    {
        public const string PasswordRegex = UserValidationRules.PasswordRegex;
    }
}
