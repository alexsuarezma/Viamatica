using System.Threading.Tasks;
using Abp.Application.Services;
using StarterKit.Project.App.Security.Welcome.Dto;

namespace StarterKit.Project.App.Security.Welcome
{
    public interface IWelcomeAppService : IApplicationService
    {
        Task<WelcomeSummaryDto> GetSummary();
    }
}
