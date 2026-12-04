using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.Timing;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Time;

namespace StarterKit.Project.App.Memberships.Payments
{
    /// <summary>Pagos de la membresía vigente (S-47). No se editan; anular = borrado lógico.</summary>
    public class PaymentManager : ProjectDomainServiceBase
    {
        private readonly IRepository<Payment> _paymentRepository;
        private readonly IRepository<PaymentMethod> _paymentMethodRepository;
        private readonly MembershipManager _membershipManager;
        private readonly IBusinessClock _businessClock;

        public PaymentManager(
            IRepository<Payment> paymentRepository,
            IRepository<PaymentMethod> paymentMethodRepository,
            MembershipManager membershipManager,
            IBusinessClock businessClock)
        {
            _paymentRepository = paymentRepository;
            _paymentMethodRepository = paymentMethodRepository;
            _membershipManager = membershipManager;
            _businessClock = businessClock;
        }

        /// <summary>
        /// Forma de pago por defecto: la de la membresía. Lanza <c>MemberWithoutCurrentMembership</c>, <c>PaymentAmountInvalid</c>
        /// o <c>PaymentMethodInactive</c>.
        /// </summary>
        public virtual async Task<Payment> RegisterAsync(int memberId, decimal amount, int? paymentMethodId = null)
        {
            var membership = await _membershipManager.GetCurrentAsync(memberId)
                             ?? throw new BusinessRuleException("MemberWithoutCurrentMembership");
            var paymentMethod = await _paymentMethodRepository.GetAsync(paymentMethodId ?? membership.PaymentMethodId);

            var payment = Payment.Register(membership, paymentMethod, amount, Clock.Now, _businessClock.Today);
            await _paymentRepository.InsertAsync(payment);
            return payment;
        }

        /// <summary>Anulación (borrado lógico).</summary>
        public virtual async Task AnnulAsync(int paymentId)
        {
            await _paymentRepository.DeleteAsync(paymentId);
        }
    }
}
