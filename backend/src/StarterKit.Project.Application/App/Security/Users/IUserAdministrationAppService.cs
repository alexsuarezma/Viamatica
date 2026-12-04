using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Security.Users.Dto;

namespace StarterKit.Project.App.Security.Users
{
    public interface IUserAdministrationAppService : IApplicationService
    {
        Task<PagedResultDto<UserListDto>> GetAll(GetUsersInput input);
        Task<GetUserForEditOutput> GetForEdit(EntityDto<long> input);
        Task<UserListDto> CreateOrEdit(CreateOrEditUserDto input);
        Task Delete(EntityDto<long> input);
        Task<UserListDto> Approve(EntityDto<long> input);
        Task<UserListDto> Reject(RejectUserInput input);
        Task<UserListDto> ChangeStatus(ChangeUserStatusInput input);
        Task<UserListDto> Unlock(EntityDto<long> input);
        Task<PagedResultDto<UserListDto>> GetPendingApprovals(PagedAndSortedResultRequestDto input);
        Task<ListResultDto<RoleLookupDto>> GetAssignableRoles();
    }
}
