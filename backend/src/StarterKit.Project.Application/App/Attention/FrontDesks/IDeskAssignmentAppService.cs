using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Attention.FrontDesks.Dto;

namespace StarterKit.Project.App.Attention.FrontDesks
{
    public interface IDeskAssignmentAppService : IApplicationService
    {
        Task<ListResultDto<DeskBoardItemDto>> GetDeskBoard();
        Task<PagedResultDto<DeskAssignmentDto>> GetAll(GetDeskAssignmentsInput input);
        Task<ListResultDto<AdvisorLookupDto>> GetAssignableAdvisors();
        Task<DeskAssignmentDto> Assign(AssignAdvisorInput input);
        Task Unassign(AssignAdvisorInput input);
    }
}
