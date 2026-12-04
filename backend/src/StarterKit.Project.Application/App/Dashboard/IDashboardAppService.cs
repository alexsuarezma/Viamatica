using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Dashboard.Dto;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Dashboard
{
    public interface IDashboardAppService : IApplicationService
    {
        Task<UserIndicatorsDto> GetUserIndicators();
        Task<ListResultDto<DeskIndicatorDto>> GetDeskIndicators(DateRangeInput input);
        Task<StaffIndicatorsDto> GetStaffIndicators(DateRangeInput input);
    }
}
