using System;
using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Memberships.Payments
{
    /// <summary>
    /// Pago (<c>payment</c>) de la membresía vigente del socio (S-47). No se edita; anular = borrado lógico.
    /// Un pago no modifica las fechas de la membresía.
    /// </summary>
    public class Payment : FullAuditedEntity<int>
    {
        /// <summary>Instante del pago (UTC).</summary>
        public DateTime PaymentDate { get; private set; }

        public decimal Amount { get; private set; }

        public int MemberId { get; private set; }

        public int MembershipId { get; private set; }

        public int PaymentMethodId { get; private set; }

        protected Payment()
        {
        }

        /// <summary>
        /// Lanza <c>PaymentAmountInvalid</c>, <c>MemberWithoutCurrentMembership</c> o <c>PaymentMethodInactive</c>.
        /// La membresía debe estar guardada (en la inscripción, el manager la inserta antes en la misma UoW).
        /// </summary>
        public static Payment Register(Membership membership, PaymentMethod paymentMethod, decimal amount, DateTime now, DateOnly today)
        {
            if (membership == null)
            {
                throw new ArgumentNullException(nameof(membership));
            }

            if (paymentMethod == null)
            {
                throw new ArgumentNullException(nameof(paymentMethod));
            }

            if (!MoneyRules.IsValidAmount(amount))
            {
                throw new BusinessRuleException("PaymentAmountInvalid");
            }

            if (!membership.IsCurrent(today))
            {
                throw new BusinessRuleException("MemberWithoutCurrentMembership");
            }

            if (membership.IsTransient())
            {
                throw new InvalidOperationException("La membresía debe estar guardada.");
            }

            paymentMethod.EnsureActive();

            return new Payment
            {
                PaymentDate = now,
                Amount = amount,
                MemberId = membership.MemberId,
                MembershipId = membership.Id,
                PaymentMethodId = paymentMethod.Id
            };
        }
    }
}
