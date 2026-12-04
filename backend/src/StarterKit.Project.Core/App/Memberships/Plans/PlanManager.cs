using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Entities;
using Abp.Domain.Repositories;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Time;

namespace StarterKit.Project.App.Memberships.Plans
{
    /// <summary>Nombre único entre no eliminados y no se elimina un plan con membresías vigentes (S-49).</summary>
    public class PlanManager : ProjectDomainServiceBase
    {
        private readonly IRepository<Plan> _planRepository;
        private readonly IRepository<Membership> _membershipRepository;
        private readonly IBusinessClock _businessClock;

        public PlanManager(IRepository<Plan> planRepository, IRepository<Membership> membershipRepository, IBusinessClock businessClock)
        {
            _planRepository = planRepository;
            _membershipRepository = membershipRepository;
            _businessClock = businessClock;
        }

        /// <summary>Lanza <c>PlanNameAlreadyExists</c> o <c>PlanDataInvalid</c>.</summary>
        public virtual async Task<Plan> CreateAsync(string name, string description, int durationMonths, decimal price)
        {
            var plan = Plan.Create(name, description, durationMonths, price);
            await EnsureUniqueNameAsync(plan.Name, null);
            await _planRepository.InsertAsync(plan);
            return plan;
        }

        public virtual async Task<Plan> UpdateAsync(int planId, string name, string description, int durationMonths, decimal price)
        {
            var plan = await GetWithBenefitsAsync(planId);
            plan.Update(name, description, durationMonths, price);
            await EnsureUniqueNameAsync(plan.Name, plan.Id);
            return plan;
        }

        /// <summary>Borrado lógico del plan y sus beneficios. Lanza <c>PlanHasCurrentMemberships</c>.</summary>
        public virtual async Task DeleteAsync(int planId)
        {
            var today = _businessClock.Today;
            var hasCurrent = await _membershipRepository.CountAsync(m =>
                m.PlanId == planId &&
                (m.StatusId == MembershipStatusIds.Active || m.StatusId == MembershipStatusIds.PlanChange) &&
                m.EndDate >= today) > 0;
            if (hasCurrent)
            {
                throw new BusinessRuleException("PlanHasCurrentMemberships");
            }

            var plan = await GetWithBenefitsAsync(planId);
            foreach (var benefitId in plan.Benefits.Select(b => b.Id).ToList())
            {
                plan.RemoveBenefit(benefitId);
            }

            await _planRepository.DeleteAsync(plan);
        }

        public virtual async Task<Plan> GetWithBenefitsAsync(int planId)
        {
            var plan = await AsyncQueryableExecuter.FirstOrDefaultAsync(
                _planRepository.GetAllIncluding(p => p.Benefits).Where(p => p.Id == planId));
            return plan ?? throw new EntityNotFoundException(typeof(Plan), planId);
        }

        private async Task EnsureUniqueNameAsync(string name, int? exceptId)
        {
            var normalized = name.ToUpperInvariant();
            if (await _planRepository.CountAsync(p => p.Name.ToUpper() == normalized && p.Id != exceptId) > 0)
            {
                throw new BusinessRuleException("PlanNameAlreadyExists");
            }
        }
    }
}
