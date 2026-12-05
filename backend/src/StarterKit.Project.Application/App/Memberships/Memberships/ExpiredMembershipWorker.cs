using System.Linq;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.Threading.BackgroundWorkers;
using Abp.Threading.Timers;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Shared.Time;

namespace StarterKit.Project.App.Memberships.Memberships
{
    /// <summary>
    /// Marca VEN las membresías vigentes cuya fecha de fin ya pasó (decisión P-07: job diario; el marcado perezoso de
    /// <see cref="MembershipManager"/> lo complementa). Corre cada hora y es idempotente, así cubre el cambio de día de negocio.
    /// </summary>
    public class ExpiredMembershipWorker : PeriodicBackgroundWorkerBase, ISingletonDependency
    {
        public const int PeriodMilliseconds = 60 * 60 * 1000;

        private readonly IRepository<Membership> _membershipRepository;
        private readonly IBusinessClock _businessClock;

        public ExpiredMembershipWorker(AbpTimer timer, IRepository<Membership> membershipRepository, IBusinessClock businessClock)
            : base(timer)
        {
            _membershipRepository = membershipRepository;
            _businessClock = businessClock;
            Timer.Period = PeriodMilliseconds;
            Timer.RunOnStart = true;
        }

        [UnitOfWork]
        protected override void DoWork()
        {
            var today = _businessClock.Today;
            var due = _membershipRepository.GetAll()
                .Where(m => (m.StatusId == MembershipStatusIds.Active || m.StatusId == MembershipStatusIds.PlanChange) && m.EndDate < today)
                .ToList();

            foreach (var membership in due)
            {
                membership.Expire(today);
            }

            if (due.Count > 0)
            {
                Logger.Info($"Membresías vencidas marcadas VEN: {due.Count}");
            }
        }
    }
}