using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Memberships.Memberships.Dto;

namespace StarterKit.Project.App.Memberships.Memberships
{
    public interface IMembershipAppService : IApplicationService
    {
        Task<PagedResultDto<MembershipDto>> GetAll(GetMembershipsInput input);
        Task<MembershipDto> Get(EntityDto<int> input);
        Task<MembershipDto> GetCurrentByMember(EntityDto<int> input);
        Task<ListResultDto<PaymentMethodChangeDto>> GetPaymentMethodChanges(EntityDto<int> input);
        Task<EnrollOutput> Enroll(EnrollInput input);
        Task<MembershipDto> ChangePlan(ChangePlanInput input);
        Task<MembershipDto> ChangePaymentMethod(ChangePaymentMethodInput input);
        Task<MembershipDto> Cancel(CancelMembershipInput input);
    }
}
