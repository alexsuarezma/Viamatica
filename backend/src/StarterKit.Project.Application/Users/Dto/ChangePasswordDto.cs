using System.ComponentModel.DataAnnotations;
using Abp.Auditing;

namespace StarterKit.Project.Users.Dto
{
    public class ChangePasswordDto
    {
        [Required]
        [DisableAuditing]
        public string CurrentPassword { get; set; }

        [Required]
        [DisableAuditing]
        public string NewPassword { get; set; }
    }
}
