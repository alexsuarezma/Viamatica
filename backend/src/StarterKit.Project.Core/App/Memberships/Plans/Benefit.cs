using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Memberships.Plans
{
    /// <summary>Beneficio de un plan (<c>benefit</c>). Hijo de <see cref="Plan"/>: se agrega, renombra y quita desde la raíz.</summary>
    public class Benefit : FullAuditedEntity<int>
    {
        public const int MaxNameLength = 50;

        public int PlanId { get; private set; }

        public string Name { get; private set; }

        protected Benefit()
        {
        }

        internal static Benefit Create(int planId, string name)
        {
            var benefit = new Benefit { PlanId = planId };
            benefit.Rename(name);
            return benefit;
        }

        internal void Rename(string name)
        {
            Name = DomainGuard.RequiredText(name, nameof(name), MaxNameLength);
        }
    }
}
