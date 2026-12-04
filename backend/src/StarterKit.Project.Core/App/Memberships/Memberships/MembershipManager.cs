using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.Timing;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Memberships.Payments;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Time;

namespace StarterKit.Project.App.Memberships.Memberships
{
    /// <summary>
    /// Inscripción, cambio de plan, cancelación y cambio de forma de pago (S-41 a S-46). La membresía vigente vencida se marca
    /// VEN de forma perezosa antes de operar: si no, ocuparía el único parcial de vigentes y la inscripción fallaría en la BD.
    /// </summary>
    public class MembershipManager : ProjectDomainServiceBase
    {
        private readonly IRepository<Membership> _membershipRepository;
        private readonly IRepository<Member> _memberRepository;
        private readonly IRepository<Plan> _planRepository;
        private readonly IRepository<PaymentMethod> _paymentMethodRepository;
        private readonly IRepository<Payment> _paymentRepository;
        private readonly IBusinessClock _businessClock;

        public MembershipManager(
            IRepository<Membership> membershipRepository,
            IRepository<Member> memberRepository,
            IRepository<Plan> planRepository,
            IRepository<PaymentMethod> paymentMethodRepository,
            IRepository<Payment> paymentRepository,
            IBusinessClock businessClock)
        {
            _membershipRepository = membershipRepository;
            _memberRepository = memberRepository;
            _planRepository = planRepository;
            _paymentMethodRepository = paymentMethodRepository;
            _paymentRepository = paymentRepository;
            _businessClock = businessClock;
        }

        /// <summary>Membresía vigente del socio o null. Si estaba vencida, la marca VEN (S-46).</summary>
        public virtual async Task<Membership> GetCurrentAsync(int memberId)
        {
            var today = _businessClock.Today;
            var candidates = await _membershipRepository.GetAllListAsync(m =>
                m.MemberId == memberId &&
                (m.StatusId == MembershipStatusIds.Active || m.StatusId == MembershipStatusIds.PlanChange));

            Membership current = null;
            foreach (var membership in candidates)
            {
                if (membership.Expire(today))
                {
                    continue;
                }

                current = membership;
            }

            if (candidates.Any(m => m.StatusId == MembershipStatusIds.Expired))
            {
                await CurrentUnitOfWork.SaveChangesAsync();
            }

            return current;
        }

        /// <summary>
        /// Inscripción con su pago inicial igual al precio del plan (S-42). Lanza <c>MemberInactive</c>,
        /// <c>MemberHasCurrentMembership</c>, <c>PlanInactive</c> o <c>PaymentMethodInactive</c>.
        /// </summary>
        public virtual async Task<(Membership Membership, Payment Payment)> EnrollAsync(int memberId, int planId, int paymentMethodId)
        {
            await EnsureActiveMemberAsync(memberId);
            if (await GetCurrentAsync(memberId) != null)
            {
                throw new BusinessRuleException("MemberHasCurrentMembership");
            }

            var today = _businessClock.Today;
            var plan = await _planRepository.GetAsync(planId);
            var paymentMethod = await _paymentMethodRepository.GetAsync(paymentMethodId);

            var membership = Membership.Enroll(memberId, plan, paymentMethod, today);
            await _membershipRepository.InsertAndGetIdAsync(membership);

            var payment = Payment.Register(membership, paymentMethod, plan.Price, Clock.Now, today);
            await _paymentRepository.InsertAsync(payment);
            return (membership, payment);
        }

        /// <summary>Lanza <c>MemberInactive</c>, <c>MembershipNotCurrent</c>, <c>SamePlan</c> o <c>PlanInactive</c>.</summary>
        public virtual async Task<Membership> ChangePlanAsync(int memberId, int newPlanId)
        {
            await EnsureActiveMemberAsync(memberId);
            var current = await GetRequiredCurrentAsync(memberId);
            var plan = await _planRepository.GetAsync(newPlanId);

            var next = current.ChangePlan(plan, _businessClock.Today);
            // La anterior pasa a REE antes del INSERT: el único parcial admite una sola vigente por socio.
            await CurrentUnitOfWork.SaveChangesAsync();
            await _membershipRepository.InsertAsync(next);
            return next;
        }

        /// <summary>Lanza <c>MembershipNotCurrent</c>.</summary>
        public virtual async Task<Membership> CancelAsync(int memberId, string reason)
        {
            var current = await GetRequiredCurrentAsync(memberId);
            current.Cancel(_businessClock.Today, reason);
            return current;
        }

        /// <summary>Lanza <c>MembershipNotCurrent</c>, <c>SamePaymentMethod</c> o <c>PaymentMethodInactive</c>.</summary>
        public virtual async Task<MembershipPaymentMethodChange> ChangePaymentMethodAsync(int memberId, int paymentMethodId, long changedByUserId)
        {
            var current = await GetRequiredCurrentAsync(memberId);
            var paymentMethod = await _paymentMethodRepository.GetAsync(paymentMethodId);
            return current.ChangePaymentMethod(paymentMethod, changedByUserId, Clock.Now, _businessClock.Today);
        }

        private async Task<Membership> GetRequiredCurrentAsync(int memberId)
        {
            return await GetCurrentAsync(memberId) ?? throw new BusinessRuleException("MembershipNotCurrent");
        }

        private async Task EnsureActiveMemberAsync(int memberId)
        {
            var member = await _memberRepository.GetAsync(memberId);
            if (!member.IsActive)
            {
                throw new BusinessRuleException("MemberInactive");
            }
        }
    }
}
