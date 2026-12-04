using System.Threading.Tasks;
using StarterKit.Project.Configuration.Dto;

namespace StarterKit.Project.Configuration
{
    public interface IConfigurationAppService
    {
        Task ChangeUiTheme(ChangeUiThemeInput input);
    }
}
