using System.Threading.Tasks;
using Abp.Configuration;
using Abp.UI;
using Abp.Zero.Configuration;
using StarterKit.Project.Authorization.Accounts.Dto;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.Authorization.Accounts
{
    public class AccountAppService : ProjectAppServiceBase, IAccountAppService
    {
        public const string PasswordRegex = UserValidationRules.PasswordRegex;

        private readonly UserRegistrationManager _userRegistrationManager;

        public AccountAppService(
            UserRegistrationManager userRegistrationManager)
        {
            _userRegistrationManager = userRegistrationManager;
        }

        public async Task<RegisterOutput> Register(RegisterInput input)
        {
            if (!UserValidationRules.IsValidUserName(input.UserName))
            {
                throw new UserFriendlyException(L("UserNameRulesMessage"));
            }

            if (!UserValidationRules.IsValidPassword(input.Password))
            {
                throw new UserFriendlyException(L("PasswordRulesMessage"));
            }

            var user = await _userRegistrationManager.RegisterAsync(
                input.Name,
                input.Surname,
                input.EmailAddress,
                input.UserName,
                input.Password,
                true // Assumed email address is always confirmed. Change this if you want to implement email confirmation.
            );

            var isEmailConfirmationRequiredForLogin = await SettingManager.GetSettingValueAsync<bool>(AbpZeroSettingNames.UserManagement.IsEmailConfirmationRequiredForLogin);

            return new RegisterOutput
            {
                CanLogin = user.IsActive && (user.IsEmailConfirmed || !isEmailConfirmationRequiredForLogin)
            };
        }
    }
}
