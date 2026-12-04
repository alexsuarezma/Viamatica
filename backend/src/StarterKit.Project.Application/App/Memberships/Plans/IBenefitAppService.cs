using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Memberships.Plans.Dto;

namespace StarterKit.Project.App.Memberships.Plans
{
    public interface IBenefitAppService : IApplicationService
    {
        Task<PagedResultDto<BenefitDto>> GetAll(GetBenefitsInput input);
        Task<CreateOrEditBenefitDto> GetForEdit(EntityDto<int> input);
        Task<BenefitDto> CreateOrEdit(CreateOrEditBenefitDto input);
        Task Delete(EntityDto<int> input);
    }
}
