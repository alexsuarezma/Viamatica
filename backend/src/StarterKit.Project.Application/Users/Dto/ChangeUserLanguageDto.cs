using System.ComponentModel.DataAnnotations;

namespace StarterKit.Project.Users.Dto
{
    public class ChangeUserLanguageDto
    {
        [Required]
        public string LanguageName { get; set; }
    }
}