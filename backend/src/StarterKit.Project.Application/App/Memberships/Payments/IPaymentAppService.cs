using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Memberships.Payments.Dto;

namespace StarterKit.Project.App.Memberships.Payments
{
    public interface IPaymentAppService : IApplicationService
    {
        Task<PagedResultDto<PaymentDto>> GetAll(GetPaymentsInput input);
        Task<PaymentDto> Get(EntityDto<int> input);
        Task<PaymentDto> Create(CreatePaymentInput input);
        Task Delete(EntityDto<int> input);
    }

}
