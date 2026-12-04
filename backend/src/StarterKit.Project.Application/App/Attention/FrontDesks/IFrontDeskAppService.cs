using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Attention.FrontDesks.Dto;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Attention.FrontDesks
{
    public interface IFrontDeskAppService : IApplicationService
    {
        Task<PagedResultDto<FrontDeskDto>> GetAll(GetFrontDesksInput input);
        Task<CreateOrEditFrontDeskDto> GetForEdit(EntityDto<int> input);
        Task<FrontDeskDto> CreateOrEdit(CreateOrEditFrontDeskDto input);
        Task Delete(EntityDto<int> input);
        Task<FrontDeskDto> ChangeStatus(ChangeFrontDeskStatusInput input);
        Task<ListResultDto<LookupDto<int>>> GetLookup(GetFrontDeskLookupInput input);
    }
}
