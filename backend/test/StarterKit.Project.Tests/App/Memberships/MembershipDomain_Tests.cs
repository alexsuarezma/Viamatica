using System;
using System.Linq;
using Shouldly;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Memberships.Payments;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Shared.Domain;
using Xunit;

namespace StarterKit.Project.Tests.App.Memberships
{
    public class MembershipDomain_Tests
    {
        private static readonly DateOnly Today = new(2026, 12, 4);
        private static readonly DateTime Now = new(2026, 12, 4, 15, 0, 0, DateTimeKind.Utc);
        private const int MemberId = 3;
        private const long AdvisorId = 20;

        [Theory]
        [InlineData(0, 10)]
        [InlineData(37, 10)]
        [InlineData(1, 0)]
        [InlineData(1, -5)]
        [InlineData(1, 10.555)]
        public void Plan_valida_duracion_y_precio(int months, double price)
        {
            Should.Throw<BusinessRuleException>(() => Plan.Create("Mensual", null, months, (decimal)price)).Key.ShouldBe("PlanDataInvalid");
        }

        [Fact]
        public void Beneficios_se_gestionan_desde_el_plan()
        {
            var plan = Plan.Create("Mensual", "Acceso libre", 1, 30m);
            var benefit = plan.AddBenefit("Duchas");
            benefit.Id = 1;
            Should.Throw<BusinessRuleException>(() => plan.AddBenefit(" duchas ")).Key.ShouldBe("BenefitNameAlreadyExists");

            plan.RenameBenefit(1, "Duchas y lockers");
            plan.Benefits.Single().Name.ShouldBe("Duchas y lockers");
            plan.RemoveBenefit(1);
            plan.Benefits.ShouldBeEmpty();
        }

        [Fact]
        public void Inscripcion_activa_por_la_duracion_del_plan()
        {
            var membership = Enroll(SavedPlan(1, months: 3));

            membership.StatusId.ShouldBe(MembershipStatusIds.Active);
            membership.StartDate.ShouldBe(Today);
            membership.EndDate.ShouldBe(Today.AddMonths(3));
            membership.IsCurrent(Today).ShouldBeTrue();
        }

        [Fact]
        public void Inscripcion_con_plan_o_forma_inactivos_falla()
        {
            var plan = SavedPlan(1);
            plan.Deactivate();
            Should.Throw<BusinessRuleException>(() => Membership.Enroll(MemberId, plan, Cash(), Today)).Key.ShouldBe("PlanInactive");

            var method = Cash();
            method.Deactivate();
            Should.Throw<BusinessRuleException>(() => Membership.Enroll(MemberId, SavedPlan(2), method, Today))
                .Key.ShouldBe("PaymentMethodInactive");
        }

        [Fact]
        public void Cambio_de_plan_reemplaza_y_conserva_fecha_de_fin()
        {
            var current = Enroll(SavedPlan(1, months: 12));
            current.Id = 100;
            var later = Today.AddMonths(2);

            Should.Throw<BusinessRuleException>(() => current.ChangePlan(SavedPlan(1), later)).Key.ShouldBe("SamePlan");

            var next = current.ChangePlan(SavedPlan(2, months: 1), later);

            current.StatusId.ShouldBe(MembershipStatusIds.Replaced);
            next.StatusId.ShouldBe(MembershipStatusIds.PlanChange);
            next.StartDate.ShouldBe(later);
            next.EndDate.ShouldBe(current.EndDate);
            next.PreviousMembershipId.ShouldBe(100);
            next.PaymentMethodId.ShouldBe(current.PaymentMethodId);
            Should.Throw<BusinessRuleException>(() => current.ChangePlan(SavedPlan(3), later)).Key.ShouldBe("MembershipNotCurrent");
        }

        [Fact]
        public void Cancelar_fija_fecha_de_fin_hoy()
        {
            var membership = Enroll(SavedPlan(1, months: 12));
            var later = Today.AddDays(10);
            membership.Cancel(later, " Se muda ");

            membership.StatusId.ShouldBe(MembershipStatusIds.Cancelled);
            membership.EndDate.ShouldBe(later);
            membership.CancellationDate.ShouldBe(later);
            membership.CancellationReason.ShouldBe("Se muda");
            Should.Throw<BusinessRuleException>(() => membership.Cancel(later, null)).Key.ShouldBe("MembershipNotCurrent");
        }

        [Fact]
        public void Cambio_de_forma_de_pago_guarda_historial()
        {
            var membership = Enroll(SavedPlan(1));
            membership.Id = 100;

            Should.Throw<BusinessRuleException>(() => membership.ChangePaymentMethod(Cash(), AdvisorId, Now, Today)).Key.ShouldBe("SamePaymentMethod");

            var card = PaymentMethod.CreateSystem(PaymentMethodIds.CreditCard, "Tarjeta de crédito");
            var change = membership.ChangePaymentMethod(card, AdvisorId, Now, Today);

            membership.PaymentMethodId.ShouldBe(PaymentMethodIds.CreditCard);
            change.PreviousPaymentMethodId.ShouldBe(PaymentMethodIds.Cash);
            change.NewPaymentMethodId.ShouldBe(PaymentMethodIds.CreditCard);
            change.ChangedByUserId.ShouldBe(AdvisorId);
            change.ChangeTime.ShouldBe(Now);
            membership.PaymentMethodChanges.Count.ShouldBe(1);
        }

        [Fact]
        public void Vence_cuando_la_fecha_de_fin_pasa()
        {
            var membership = Enroll(SavedPlan(1, months: 1));
            membership.Expire(membership.EndDate).ShouldBeFalse();
            membership.IsCurrent(membership.EndDate.AddDays(1)).ShouldBeFalse();
            membership.Expire(membership.EndDate.AddDays(1)).ShouldBeTrue();
            membership.StatusId.ShouldBe(MembershipStatusIds.Expired);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(10.001)]
        [InlineData(100000000)]
        public void Pago_con_monto_invalido(double amount)
        {
            var membership = Enroll(SavedPlan(1));
            membership.Id = 100;
            Should.Throw<BusinessRuleException>(() => Payment.Register(membership, Cash(), (decimal)amount, Now, Today))
                .Key.ShouldBe("PaymentAmountInvalid");
        }

        [Fact]
        public void Pago_de_membresia_vigente()
        {
            var membership = Enroll(SavedPlan(1));
            membership.Id = 100;
            var payment = Payment.Register(membership, Cash(), 30.50m, Now, Today);

            payment.MemberId.ShouldBe(MemberId);
            payment.MembershipId.ShouldBe(100);
            payment.PaymentMethodId.ShouldBe(PaymentMethodIds.Cash);

            membership.Cancel(Today, null);
            Should.Throw<BusinessRuleException>(() => Payment.Register(membership, Cash(), 10m, Now, Today.AddDays(1)))
                .Key.ShouldBe("MemberWithoutCurrentMembership");
        }

        private static Plan SavedPlan(int id, int months = 1)
        {
            var plan = Plan.Create("Plan " + id, null, months, 30m);
            plan.Id = id;
            return plan;
        }

        private static PaymentMethod Cash() => PaymentMethod.CreateSystem(PaymentMethodIds.Cash, "Efectivo");

        private static Membership Enroll(Plan plan) => Membership.Enroll(MemberId, plan, Cash(), Today);
    }
}
