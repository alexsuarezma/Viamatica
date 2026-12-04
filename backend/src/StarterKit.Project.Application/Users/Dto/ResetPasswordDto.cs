using System.ComponentModel.DataAnnotations;
using Abp.Auditing;

namespace StarterKit.Project.Users.Dto
{
    public class ResetPasswordDto
    {
        [Required]
        [DisableAuditing]
        public string AdminPassword { get; set; }

        [Required]
        public long UserId { get; set; }

        [Required]
        [DisableAuditing]
        public string NewPassword { get; set; }
    }
}
