using System;
using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Memberships.Memberships
{
    /// <summary>Historial de cambios de forma de pago (quién y cuándo, S-45). Hijo de <see cref="Membership"/>; sólo inserción.</summary>
    public class MembershipPaymentMethodChange : CreationAuditedEntity<int>
    {
        public int MembershipId { get; private set; }

        public int PreviousPaymentMethodId { get; private set; }

        public int NewPaymentMethodId { get; private set; }

        public long ChangedByUserId { get; private set; }

        /// <summary>Instante del cambio (UTC).</summary>
        public DateTime ChangeTime { get; private set; }

        protected MembershipPaymentMethodChange()
        {
        }

        internal static MembershipPaymentMethodChange Create(
            int membershipId, int previousPaymentMethodId, int newPaymentMethodId, long changedByUserId, DateTime now)
        {
            if (previousPaymentMethodId == newPaymentMethodId)
            {
                throw new BusinessRuleException("SamePaymentMethod");
            }

            return new MembershipPaymentMethodChange
            {
                MembershipId = membershipId,
                PreviousPaymentMethodId = previousPaymentMethodId,
                NewPaymentMethodId = newPaymentMethodId,
                ChangedByUserId = DomainGuard.PositiveId(changedByUserId, nameof(changedByUserId)),
                ChangeTime = now
            };
        }
    }
}
