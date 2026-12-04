using System;
using System.Collections.Generic;
using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Memberships.Memberships
{
    /// <summary>
    /// Membresía de un socio (<c>membership</c>). "Vigente" = ACT o CPL y con <see cref="EndDate"/> &gt;= hoy.
    /// Que el socio tenga una sola vigente y esté activo lo valida <c>MembershipManager</c> (respaldo: único parcial en BD).
    /// Las fechas son fechas de negocio (<c>IBusinessClock.Today</c>).
    /// </summary>
    public class Membership : FullAuditedEntity<int>
    {
        public const int MaxCancellationReasonLength = 250;

        private readonly List<MembershipPaymentMethodChange> _paymentMethodChanges = new();

        public DateOnly StartDate { get; private set; }

        public DateOnly EndDate { get; private set; }

        public int PlanId { get; private set; }

        public string StatusId { get; private set; }

        public int MemberId { get; private set; }

        public int PaymentMethodId { get; private set; }

        /// <summary>Membresía reemplazada por un cambio de plan.</summary>
        public int? PreviousMembershipId { get; private set; }

        public DateOnly? CancellationDate { get; private set; }

        public string CancellationReason { get; private set; }

        public IReadOnlyCollection<MembershipPaymentMethodChange> PaymentMethodChanges => _paymentMethodChanges.AsReadOnly();

        protected Membership()
        {
        }

        /// <summary>Inscripción (S-42): ACT desde hoy por la duración del plan. Lanza <c>PlanInactive</c> / <c>PaymentMethodInactive</c>.</summary>
        public static Membership Enroll(int memberId, Plan plan, PaymentMethod paymentMethod, DateOnly today)
        {
            if (memberId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(memberId));
            }

            EnsurePlanAvailable(plan);
            EnsurePaymentMethodAvailable(paymentMethod);

            return new Membership
            {
                MemberId = memberId,
                PlanId = plan.Id,
                PaymentMethodId = paymentMethod.Id,
                StartDate = today,
                EndDate = today.AddMonths(plan.DurationMonths),
                StatusId = MembershipStatusIds.Active
            };
        }

        /// <summary>ACT o CPL, sin mirar la fecha.</summary>
        public bool HasCurrentStatus => MembershipStatusIds.IsCurrent(StatusId);

        public bool IsCurrent(DateOnly today) => HasCurrentStatus && EndDate >= today;

        /// <summary>Vigente por estado pero con la fecha de fin ya pasada (S-46).</summary>
        public bool IsDue(DateOnly today) => HasCurrentStatus && EndDate < today;

        /// <summary>Marca VEN si corresponde. Devuelve true si cambió.</summary>
        public bool Expire(DateOnly today)
        {
            if (!IsDue(today))
            {
                return false;
            }

            StatusId = MembershipStatusIds.Expired;
            return true;
        }

        /// <summary>
        /// Cambio de plan (S-43): esta membresía pasa a REE y se devuelve una nueva en CPL con <c>StartDate</c> = hoy,
        /// la misma <see cref="EndDate"/> y la misma forma de pago. Lanza <c>MembershipNotCurrent</c>, <c>SamePlan</c> o <c>PlanInactive</c>.
        /// </summary>
        public Membership ChangePlan(Plan newPlan, DateOnly today)
        {
            EnsureCurrent(today);
            if (newPlan == null)
            {
                throw new ArgumentNullException(nameof(newPlan));
            }

            if (newPlan.Id == PlanId)
            {
                throw new BusinessRuleException("SamePlan");
            }

            EnsurePlanAvailable(newPlan);
            if (IsTransient())
            {
                throw new InvalidOperationException("La membresía anterior debe estar guardada.");
            }

            StatusId = MembershipStatusIds.Replaced;

            return new Membership
            {
                MemberId = MemberId,
                PlanId = newPlan.Id,
                PaymentMethodId = PaymentMethodId,
                StartDate = today,
                EndDate = EndDate,
                StatusId = MembershipStatusIds.PlanChange,
                PreviousMembershipId = Id
            };
        }

        /// <summary>Cancelación (S-44): CAN y <see cref="EndDate"/> = hoy. Lanza <c>MembershipNotCurrent</c>.</summary>
        public void Cancel(DateOnly today, string reason)
        {
            EnsureCurrent(today);
            CancellationReason = DomainGuard.OptionalText(reason, nameof(reason), MaxCancellationReasonLength);
            CancellationDate = today;
            EndDate = today < StartDate ? StartDate : today;
            StatusId = MembershipStatusIds.Cancelled;
        }

        /// <summary>
        /// Cambio de forma de pago (S-45) con historial de quién y cuándo.
        /// Lanza <c>MembershipNotCurrent</c>, <c>SamePaymentMethod</c> o <c>PaymentMethodInactive</c>.
        /// </summary>
        public MembershipPaymentMethodChange ChangePaymentMethod(PaymentMethod newPaymentMethod, long changedByUserId, DateTime now, DateOnly today)
        {
            EnsureCurrent(today);
            if (newPaymentMethod == null)
            {
                throw new ArgumentNullException(nameof(newPaymentMethod));
            }

            if (newPaymentMethod.Id == PaymentMethodId)
            {
                throw new BusinessRuleException("SamePaymentMethod");
            }

            EnsurePaymentMethodAvailable(newPaymentMethod);

            var change = MembershipPaymentMethodChange.Create(Id, PaymentMethodId, newPaymentMethod.Id, changedByUserId, now);
            _paymentMethodChanges.Add(change);
            PaymentMethodId = newPaymentMethod.Id;
            return change;
        }

        /// <summary>Lanza <c>MembershipNotCurrent</c> si no está vigente a la fecha.</summary>
        public void EnsureCurrent(DateOnly today)
        {
            if (!IsCurrent(today))
            {
                throw new BusinessRuleException("MembershipNotCurrent");
            }
        }

        private static void EnsurePlanAvailable(Plan plan)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (plan.IsTransient())
            {
                throw new InvalidOperationException("El plan debe estar guardado.");
            }

            if (!plan.IsActive)
            {
                throw new BusinessRuleException("PlanInactive");
            }
        }

        private static void EnsurePaymentMethodAvailable(PaymentMethod paymentMethod)
        {
            if (paymentMethod == null)
            {
                throw new ArgumentNullException(nameof(paymentMethod));
            }

            paymentMethod.EnsureActive();
        }
    }
}
