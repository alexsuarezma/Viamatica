using System.ComponentModel.DataAnnotations;
using Abp.Auditing;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.Authorization.Accounts.Dto
{
    public class SendPasswordResetCodeInput
    {
        [Required]
        [EmailAddress]
        [StringLength(256)]
        [DisableAuditing]
        public string EmailAddress { get; set; }
    }

    public class ResetPasswordInput
    {
        public long UserId { get; set; }

        [Required]
        [StringLength(328)]
        [DisableAuditing]
        public string ResetCode { get; set; }

        [Required]
        [StringLength(UserValidationRules.PasswordMaxLength)]
        [DisableAuditing]
        public string Password { get; set; }
    }

    public class ResetPasswordOutput
    {
        public bool CanLogin { get; set; }
        public string UserName { get; set; }
    }
}
