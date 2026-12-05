using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.Payments.Dto;
using StarterKit.Project.App.Shared.Time;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Memberships.Payments
{
    /// <summary>Pagos (tabla <c>payment</c>), sólo Asesor. No se editan; Delete = anular (borrado lógico, S-47).</summary>
    [AbpAuthorize(PermissionNames.Pages_Memberships_Payments)]
    public class PaymentAppService : ProjectAppServiceBase, IPaymentAppService
    {
        private readonly IRepository<Payment> _paymentRepository;
        private readonly PaymentManager _paymentManager;
        private readonly MembershipReadModel _readModel;
        private readonly IBusinessClock _businessClock;

        public PaymentAppService(
            IRepository<Payment> paymentRepository,
            PaymentManager paymentManager,
            MembershipReadModel readModel,
            IBusinessClock businessClock)
        {
            _paymentRepository = paymentRepository;
            _paymentManager = paymentManager;
            _readModel = readModel;
            _businessClock = businessClock;
        }

        public async Task<PagedResultDto<PaymentDto>> GetAll(GetPaymentsInput input)
        {
            var query = _paymentRepository.GetAll()
                .WhereIf(input.MemberId.HasValue, p => p.MemberId == input.MemberId)
                .WhereIf(input.MembershipId.HasValue, p => p.MembershipId == input.MembershipId);
            if (input.From.HasValue || input.To.HasValue)
            {
                // Rango de fechas de negocio → instantes UTC según la zona del reloj de negocio.
                var offset = _businessClock.Now - Abp.Timing.Clock.Now;
                var from = (input.From ?? input.To.Value).ToDateTime(System.TimeOnly.MinValue) - offset;
                var to = (input.To ?? input.From.Value).AddDays(1).ToDateTime(System.TimeOnly.MinValue) - offset;
                query = query.Where(p => p.PaymentDate >= from && p.PaymentDate < to);
            }

            var total = await query.CountAsync();
            var items = await query.OrderByDescending(p => p.PaymentDate).PageBy(input).ToListAsync();
            return new PagedResultDto<PaymentDto>(total, await _readModel.ToDtosAsync(items));
        }

        public async Task<PaymentDto> Get(EntityDto<int> input) =>
            (await _readModel.ToDtosAsync(new[] { await _paymentRepository.GetAsync(input.Id) })).Single();

        [AbpAuthorize(PermissionNames.Pages_Memberships_Payments_Create)]
        public async Task<PaymentDto> Create(CreatePaymentInput input)
        {
            var payment = await _paymentManager.RegisterAsync(input.MemberId, input.Amount, input.PaymentMethodId);
            await CurrentUnitOfWork.SaveChangesAsync();
            return (await _readModel.ToDtosAsync(new[] { payment })).Single();
        }

        [AbpAuthorize(PermissionNames.Pages_Memberships_Payments_Delete)]
        public async Task Delete(EntityDto<int> input)
        {
            await _paymentManager.AnnulAsync(input.Id);
        }
    }
}
