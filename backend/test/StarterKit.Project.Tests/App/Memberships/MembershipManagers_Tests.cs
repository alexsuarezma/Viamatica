using System;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Shouldly;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Memberships.Payments;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Security.Menus;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Time;
using StarterKit.Project.App.Shared.ValueObjects;
using Xunit;

namespace StarterKit.Project.Tests.App.Memberships
{
    public class MembershipManagers_Tests : ManagerTestBase
    {
        private MembershipManager Memberships => Resolve<MembershipManager>();

        [Fact]
        public async Task Socio_unico_y_restauracion_del_eliminado()
        {
            var memberId = await CreateMemberAsync("0955555555");
            (await Fails(() => CreateMemberAsync("0955555555"))).ShouldBe("MemberAlreadyRegistered");

            await InUowAsync(() => Resolve<MemberManager>().DeleteAsync(memberId));
            var restored = await InUowAsync(() =>
                Resolve<MemberManager>().RegisterAsync(Identification.Create("0955555555"), Details("Luis")));

            restored.Id.ShouldBe(memberId);
            restored.FirstName.ShouldBe("Luis");
            restored.IsDeleted.ShouldBeFalse();
        }

        [Fact]
        public async Task Inscripcion_con_pago_inicial_y_una_sola_vigente()
        {
            var memberId = await CreateMemberAsync();
            var planId = await CreatePlanAsync(months: 3, price: 75.50m);

            var (membership, payment) = await InUowAsync(() => Memberships.EnrollAsync(memberId, planId, PaymentMethodIds.Cash));

            membership.StatusId.ShouldBe(MembershipStatusIds.Active);
            membership.EndDate.ShouldBe(Resolve<IBusinessClock>().Today.AddMonths(3));
            payment.Amount.ShouldBe(75.50m);
            payment.MembershipId.ShouldBe(membership.Id);
            (await Fails(() => WithUnitOfWorkAsync(() => Memberships.EnrollAsync(memberId, planId, PaymentMethodIds.Cash))))
                .ShouldBe("MemberHasCurrentMembership");
            (await Fails(() => WithUnitOfWorkAsync(() => Resolve<MemberManager>().DeleteAsync(memberId))))
                .ShouldBe("MemberHasCurrentMembership");
        }

        [Fact]
        public async Task Socio_inactivo_no_se_inscribe()
        {
            var memberId = await CreateMemberAsync(active: false);
            (await Fails(async () => await InUowAsync(async () =>
                await Memberships.EnrollAsync(memberId, await CreatePlanAsync(), PaymentMethodIds.Cash)))).ShouldBe("MemberInactive");
        }

        [Fact]
        public async Task La_vigente_vencida_se_marca_VEN_y_permite_inscribir()
        {
            var memberId = await CreateMemberAsync();
            var planId = await CreatePlanAsync(months: 1);
            var expiredId = await InUowAsync(async () =>
            {
                var plan = await Resolve<IRepository<Plan>>().GetAsync(planId);
                var cash = await Resolve<IRepository<PaymentMethod>>().GetAsync(PaymentMethodIds.Cash);
                var old = Membership.Enroll(memberId, plan, cash, Resolve<IBusinessClock>().Today.AddMonths(-3));
                return await Resolve<IRepository<Membership>>().InsertAndGetIdAsync(old);
            });

            await InUowAsync(() => Memberships.EnrollAsync(memberId, planId, PaymentMethodIds.Cash));

            (await InUowAsync(() => Resolve<IRepository<Membership>>().GetAsync(expiredId))).StatusId
                .ShouldBe(MembershipStatusIds.Expired);
        }

        [Fact]
        public async Task Cambio_de_plan_cancelacion_y_forma_de_pago()
        {
            var memberId = await CreateMemberAsync();
            await InUowAsync(async () => await Memberships.EnrollAsync(memberId, await CreatePlanAsync(months: 12), PaymentMethodIds.Cash));

            var next = await InUowAsync(async () => await Memberships.ChangePlanAsync(memberId, await CreatePlanAsync(months: 1)));
            next.StatusId.ShouldBe(MembershipStatusIds.PlanChange);
            next.PreviousMembershipId.ShouldNotBeNull();
            (await InUowAsync(() => Resolve<IRepository<Membership>>().GetAsync(next.PreviousMembershipId.Value)))
                .StatusId.ShouldBe(MembershipStatusIds.Replaced);
            (await Fails(() => InUowAsync(() => Memberships.ChangePlanAsync(memberId, next.PlanId)))).ShouldBe("SamePlan");
            (await Fails(() => InUowAsync(() => Memberships.ChangePaymentMethodAsync(memberId, PaymentMethodIds.Cash, AdminUserId))))
                .ShouldBe("SamePaymentMethod");

            var change = await InUowAsync(() => Memberships.ChangePaymentMethodAsync(memberId, PaymentMethodIds.Transfer, AdminUserId));
            change.NewPaymentMethodId.ShouldBe(PaymentMethodIds.Transfer);

            var cancelled = await InUowAsync(() => Memberships.CancelAsync(memberId, "Se muda"));
            cancelled.StatusId.ShouldBe(MembershipStatusIds.Cancelled);
            (await Fails(() => WithUnitOfWorkAsync(() => Memberships.CancelAsync(memberId, null)))).ShouldBe("MembershipNotCurrent");
        }

        [Fact]
        public async Task Pago_exige_membresia_vigente()
        {
            var memberId = await CreateMemberAsync();
            (await Fails(() => WithUnitOfWorkAsync(() => Resolve<PaymentManager>().RegisterAsync(memberId, 10m))))
                .ShouldBe("MemberWithoutCurrentMembership");

            await InUowAsync(async () => await Memberships.EnrollAsync(memberId, await CreatePlanAsync(), PaymentMethodIds.Cash));
            var payment = await InUowAsync(() => Resolve<PaymentManager>().RegisterAsync(memberId, 10m));
            payment.PaymentMethodId.ShouldBe(PaymentMethodIds.Cash);
        }

        [Fact]
        public async Task Plan_con_nombre_unico_y_no_se_elimina_con_vigentes()
        {
            var planId = await CreatePlanAsync(name: "Mensual Único");
            (await Fails(() => CreatePlanAsync(name: "MENSUAL ÚNICO"))).ShouldBe("PlanNameAlreadyExists");

            await InUowAsync(async () => await Memberships.EnrollAsync(await CreateMemberAsync(), planId, PaymentMethodIds.Cash));
            (await Fails(() => WithUnitOfWorkAsync(() => Resolve<PlanManager>().DeleteAsync(planId)))).ShouldBe("PlanHasCurrentMemberships");
        }

        [Fact]
        public async Task Menu_sin_ciclos_y_asignacion_completa_por_rol()
        {
            var manager = Resolve<MenuManager>();
            var parent = await InUowAsync(async () =>
            {
                var m = await manager.CreateAsync("Menu.Test", null, null, null, null, 1);
                await SaveAsync();
                return m.Id;
            });
            var child = await InUowAsync(async () =>
            {
                var m = await manager.CreateAsync("Menu.TestChild", "/app/x", null, null, parent, 1);
                await SaveAsync();
                return m.Id;
            });

            (await Fails(() => WithUnitOfWorkAsync(() => manager.UpdateAsync(parent, "Menu.Test", null, null, null, child, 1))))
                .ShouldBe("MenuParentInvalid");

            await InUowAsync(() => manager.SetRoleMenusAsync(2, new[] { parent, child }));
            await InUowAsync(() => manager.SetRoleMenusAsync(2, new[] { parent }));
            (await InUowAsync(() => Resolve<IRepository<RoleMenu>>().GetAllListAsync(rm => rm.RoleId == 2 && rm.MenuId == child)))
                .ShouldBeEmpty();
        }

        private static async Task<string> Fails(Func<Task> action) =>
            (await Should.ThrowAsync<BusinessRuleException>(action)).Key;
    }
}
