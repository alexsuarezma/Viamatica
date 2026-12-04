using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Members.Members.Dto;

namespace StarterKit.Project.App.Members.Members
{
    public interface IMemberAppService : IApplicationService
    {
        Task<PagedResultDto<MemberListDto>> GetAll(GetMembersInput input);
        Task<CreateOrEditMemberDto> GetForEdit(EntityDto<int> input);
        Task<MemberDto> GetByIdentification(GetByIdentificationInput input);
        Task<MemberHistoryDto> GetHistory(EntityDto<int> input);
        Task<MemberDto> CreateOrEdit(CreateOrEditMemberDto input);
        Task<MemberDto> ChangeStatus(ChangeMemberStatusInput input);
        Task Delete(EntityDto<int> input);
    }
}
