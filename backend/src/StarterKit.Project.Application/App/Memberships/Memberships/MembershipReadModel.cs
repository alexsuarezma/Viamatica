using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.Memberships.Dto;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Memberships.Payments;
using StarterKit.Project.App.Memberships.Payments.Dto;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Shared.Time;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Memberships.Memberships
{
    /// <summary>DTO de membresías, pagos y cambios de forma de pago con sus nombres en lote (los usan Member, Membership y Payment).</summary>
    public class MembershipReadModel : ITransientDependency
    {
        private readonly IRepository<Member> _memberRepository;
        private readonly IRepository<Plan> _planRepository;
        private readonly IRepository<MembershipStatus, string> _statusRepository;
        private readonly IRepository<PaymentMethod> _paymentMethodRepository;
        private readonly IRepository<Membership> _membershipRepository;
        private readonly IRepository<User, long> _userRepository;
        private readonly IBusinessClock _businessClock;

        public MembershipReadModel(
            IRepository<Member> memberRepository,
            IRepository<Plan> planRepository,
            IRepository<MembershipStatus, string> statusRepository,
            IRepository<PaymentMethod> paymentMethodRepository,
            IRepository<Membership> membershipRepository,
            IRepository<User, long> userRepository,
            IBusinessClock businessClock)
        {
            _memberRepository = memberRepository;
            _planRepository = planRepository;
            _statusRepository = statusRepository;
            _paymentMethodRepository = paymentMethodRepository;
            _membershipRepository = membershipRepository;
            _userRepository = userRepository;
            _businessClock = businessClock;
        }

        public async Task<List<MembershipDto>> ToDtosAsync(IReadOnlyCollection<Membership> memberships)
        {
            var today = _businessClock.Today;
            var members = await MemberNamesAsync(memberships.Select(m => m.MemberId));
            var plans = await _planRepository.GetAll().ToDictionaryAsync(p => p.Id, p => p.Name);
            var statuses = await _statusRepository.GetAll().ToDictionaryAsync(s => s.Id, s => s.Description);
            var methods = await PaymentMethodNamesAsync();

            return memberships.Select(m => new MembershipDto
            {
                Id = m.Id,
                MemberId = m.MemberId,
                MemberFullName = members.GetValueOrDefault(m.MemberId),
                PlanId = m.PlanId,
                PlanName = plans.GetValueOrDefault(m.PlanId),
                StatusId = m.StatusId,
                StatusDescription = statuses.GetValueOrDefault(m.StatusId),
                PaymentMethodId = m.PaymentMethodId,
                PaymentMethodDescription = methods.GetValueOrDefault(m.PaymentMethodId),
                StartDate = m.StartDate,
                EndDate = m.EndDate,
                PreviousMembershipId = m.PreviousMembershipId,
                CancellationDate = m.CancellationDate,
                CancellationReason = m.CancellationReason,
                IsCurrent = m.IsCurrent(today),
                IsExpired = m.StatusId == MembershipStatusIds.Expired || m.IsDue(today)
            }).ToList();
        }

        public async Task<MembershipDto> ToDtoAsync(Membership membership) =>
            membership == null ? null : (await ToDtosAsync(new[] { membership })).Single();

        public async Task<List<PaymentDto>> ToDtosAsync(IReadOnlyCollection<Payment> payments)
        {
            var members = await MemberNamesAsync(payments.Select(p => p.MemberId));
            var methods = await PaymentMethodNamesAsync();
            var membershipIds = payments.Select(p => p.MembershipId).Distinct().ToList();
            var planByMembership = await (from ms in _membershipRepository.GetAll()
                                          join pl in _planRepository.GetAll() on ms.PlanId equals pl.Id
                                          where membershipIds.Contains(ms.Id)
                                          select new { ms.Id, pl.Name }).ToDictionaryAsync(x => x.Id, x => x.Name);
            var creators = await UserNamesAsync(payments.Where(p => p.CreatorUserId.HasValue).Select(p => p.CreatorUserId.Value));

            return payments.Select(p => new PaymentDto
            {
                Id = p.Id,
                MemberId = p.MemberId,
                MemberFullName = members.GetValueOrDefault(p.MemberId),
                MembershipId = p.MembershipId,
                PlanName = planByMembership.GetValueOrDefault(p.MembershipId),
                PaymentMethodId = p.PaymentMethodId,
                PaymentMethodDescription = methods.GetValueOrDefault(p.PaymentMethodId),
                Amount = p.Amount,
                PaymentDate = p.PaymentDate,
                CreatorUserName = p.CreatorUserId.HasValue ? creators.GetValueOrDefault(p.CreatorUserId.Value) : null
            }).ToList();
        }

        public async Task<List<PaymentMethodChangeDto>> ToDtosAsync(IReadOnlyCollection<MembershipPaymentMethodChange> changes)
        {
            var methods = await PaymentMethodNamesAsync();
            var users = await UserNamesAsync(changes.Select(c => c.ChangedByUserId));
            return changes.Select(c => new PaymentMethodChangeDto
            {
                Id = c.Id,
                MembershipId = c.MembershipId,
                PreviousPaymentMethodDescription = methods.GetValueOrDefault(c.PreviousPaymentMethodId),
                NewPaymentMethodDescription = methods.GetValueOrDefault(c.NewPaymentMethodId),
                ChangedByUserId = c.ChangedByUserId,
                ChangedByUserName = users.GetValueOrDefault(c.ChangedByUserId),
                ChangeTime = c.ChangeTime
            }).ToList();
        }

        private async Task<Dictionary<int, string>> MemberNamesAsync(IEnumerable<int> ids)
        {
            var list = ids.Distinct().ToList();
            return await _memberRepository.GetAll().Where(m => list.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => m.FirstName + " " + m.LastName);
        }

        private Task<Dictionary<int, string>> PaymentMethodNamesAsync() =>
            _paymentMethodRepository.GetAll().ToDictionaryAsync(m => m.Id, m => m.Description);

        private async Task<Dictionary<long, string>> UserNamesAsync(IEnumerable<long> ids)
        {
            var list = ids.Distinct().ToList();
            return await _userRepository.GetAll().Where(u => list.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.UserName);
        }
    }
}
