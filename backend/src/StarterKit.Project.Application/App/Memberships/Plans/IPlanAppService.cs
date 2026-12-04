using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Memberships.Plans.Dto;

namespace StarterKit.Project.App.Memberships.Plans
{
    public interface IPlanAppService : IApplicationService
    {
        Task<PagedResultDto<PlanDto>> GetAll(GetPlansInput input);
        Task<CreateOrEditPlanDto> GetForEdit(EntityDto<int> input);
        Task<PlanDto> CreateOrEdit(CreateOrEditPlanDto input);
        Task Delete(EntityDto<int> input);
        Task<ListResultDto<PlanDto>> GetLookup();
    }
}
