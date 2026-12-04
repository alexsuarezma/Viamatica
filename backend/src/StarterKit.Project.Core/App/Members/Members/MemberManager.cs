using System;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Time;
using StarterKit.Project.App.Shared.ValueObjects;

namespace StarterKit.Project.App.Members.Members
{
    /// <summary>Datos editables del socio (todo menos la identificación, que es inmutable: S-36).</summary>
    public sealed record MemberDetails(
        string FirstName,
        string LastName,
        DateOnly BirthDate,
        string Email,
        MobilePhone Phone,
        string Address,
        EmergencyContact EmergencyContact);

    /// <summary>
    /// Registro único por identificación, también entre borrados (S-36): si la identificación es de un socio eliminado, se
    /// restaura ese registro. No se elimina un socio con membresía vigente (B09).
    /// </summary>
    public class MemberManager : ProjectDomainServiceBase
    {
        private readonly IRepository<Member> _memberRepository;
        private readonly IRepository<Membership> _membershipRepository;
        private readonly IBusinessClock _businessClock;

        public MemberManager(
            IRepository<Member> memberRepository,
            IRepository<Membership> membershipRepository,
            IBusinessClock businessClock)
        {
            _memberRepository = memberRepository;
            _membershipRepository = membershipRepository;
            _businessClock = businessClock;
        }

        /// <summary>Lanza <c>MemberAlreadyRegistered</c> o las reglas de <see cref="Member"/>.</summary>
        public virtual async Task<Member> RegisterAsync(Identification identification, MemberDetails details)
        {
            if (identification == null)
            {
                throw new ArgumentNullException(nameof(identification));
            }

            var today = _businessClock.Today;
            Member existing;
            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.SoftDelete))
            {
                existing = await _memberRepository.FirstOrDefaultAsync(m => m.Identification == identification);
            }

            if (existing != null)
            {
                if (!existing.IsDeleted)
                {
                    throw new BusinessRuleException("MemberAlreadyRegistered");
                }

                existing.Restore(details.FirstName, details.LastName, details.BirthDate, details.Email, details.Phone,
                    details.Address, details.EmergencyContact, today);
                return existing;
            }

            var member = Member.Register(details.FirstName, details.LastName, identification, details.BirthDate, details.Email,
                details.Phone, details.Address, details.EmergencyContact, today);
            await _memberRepository.InsertAsync(member);
            return member;
        }

        public virtual async Task<Member> UpdateAsync(int memberId, MemberDetails details)
        {
            var member = await _memberRepository.GetAsync(memberId);
            member.UpdateDetails(details.FirstName, details.LastName, details.BirthDate, details.Email, details.Phone,
                details.Address, details.EmergencyContact);
            return member;
        }

        /// <summary>Lanza <c>MemberHasCurrentMembership</c>.</summary>
        public virtual async Task DeleteAsync(int memberId)
        {
            var member = await _memberRepository.GetAsync(memberId);
            var today = _businessClock.Today;
            var hasCurrent = await _membershipRepository.CountAsync(m =>
                m.MemberId == memberId &&
                (m.StatusId == MembershipStatusIds.Active || m.StatusId == MembershipStatusIds.PlanChange) &&
                m.EndDate >= today) > 0;
            if (hasCurrent)
            {
                throw new BusinessRuleException("MemberHasCurrentMembership");
            }

            await _memberRepository.DeleteAsync(member);
        }
    }
}
