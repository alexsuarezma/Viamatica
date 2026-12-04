using System;
using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.Timing;
using Shouldly;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Time;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Tests.Fakes;
using Xunit;

namespace StarterKit.Project.Tests.App.Attention
{
    public class AttentionManagers_Tests : ManagerTestBase
    {
        [Fact]
        public async Task Solo_se_asignan_asesores_activos_y_en_un_solo_punto()
        {
            var deskId = await CreateDeskAsync();
            var otherDesk = await CreateDeskAsync();
            var supervisor = await CreateUserAsync(StaticRoleNames.Tenants.Supervisor);
            var advisor = await CreateUserAsync();

            (await Fails(() => AssignAsync(deskId, supervisor))).ShouldBe("UserIsNotActiveAdvisor");
            await AssignAsync(deskId, advisor);
            (await Fails(() => AssignAsync(otherDesk, advisor))).ShouldBe("AdvisorAlreadyAssigned");
        }

        [Fact]
        public async Task Maximo_2_asesores_activos_por_punto()
        {
            var deskId = await CreateDeskAsync();
            await AssignAsync(deskId, await CreateUserAsync());
            await AssignAsync(deskId, await CreateUserAsync());

            (await Fails(async () => await AssignAsync(deskId, await CreateUserAsync()))).ShouldBe("DeskMaxAdvisorsReached");
        }

        [Fact]
        public async Task No_se_desasigna_con_sesion_abierta()
        {
            var (deskId, advisorId) = await CreateDeskWithOpenSessionAsync();
            (await Fails(() => WithUnitOfWorkAsync(() => Resolve<FrontDeskManager>().UnassignAdvisorAsync(deskId, advisorId))))
                .ShouldBe("AdvisorHasOpenDeskSession");
        }

        [Fact]
        public async Task Sesion_de_punto_exclusiva()
        {
            var deskId = await CreateDeskAsync();
            var first = await CreateUserAsync();
            var second = await CreateUserAsync();
            var outsider = await CreateUserAsync();
            await AssignAsync(deskId, first);
            await AssignAsync(deskId, second);

            (await Fails(() => OpenSessionAsync(outsider, deskId))).ShouldBe("AdvisorNotAssignedToDesk");
            await OpenSessionAsync(first, deskId);
            await OpenSessionAsync(first, deskId); // idempotente
            (await Fails(() => OpenSessionAsync(second, deskId))).ShouldBe("DeskOccupied");
        }

        [Fact]
        public async Task Una_sesion_abandonada_se_cierra_al_abrir_otra()
        {
            var deskId = await CreateDeskAsync();
            var first = await CreateUserAsync();
            var second = await CreateUserAsync();
            await AssignAsync(deskId, first);
            await AssignAsync(deskId, second);
            await InUowAsync(() => Resolve<IRepository<DeskSession>>().InsertAsync(
                DeskSession.Open(deskId, first, Clock.Now.AddMinutes(-20))));

            await OpenSessionAsync(second, deskId);

            var sessions = await InUowAsync(() => Resolve<IRepository<DeskSession>>().GetAllListAsync(s => s.DeskId == deskId));
            sessions.Single(s => s.UserId == first).EndReason.ShouldBe(DeskSessionEndReasons.Abandoned);
            sessions.Single(s => s.UserId == second).IsOpen.ShouldBeTrue();
        }

        [Fact]
        public async Task Emitir_turnos_con_codigo_diario()
        {
            var (deskId, _) = await CreateDeskWithOpenSessionAsync();
            var supervisor = await CreateUserAsync(StaticRoleNames.Tenants.Supervisor);

            var first = await Issue(deskId, supervisor);
            var second = await Issue(deskId, supervisor);

            first.Code.ShouldBe("INS0001");
            second.Code.ShouldBe("INS0002");
            first.BusinessDate.ShouldBe(Resolve<IBusinessClock>().Today);
            first.Attentions.Single().IsPending.ShouldBeTrue();
        }

        [Fact]
        public async Task Punto_sin_asesores_o_secuencia_agotada()
        {
            var emptyDesk = await CreateDeskAsync();
            var supervisor = await CreateUserAsync(StaticRoleNames.Tenants.Supervisor);
            (await Fails(() => Issue(emptyDesk, supervisor))).ShouldBe("DeskHasNoAdvisors");

            var (deskId, _) = await CreateDeskWithOpenSessionAsync();
            ((FakeTicketCodeGenerator)Resolve<ITicketCodeGenerator>())
                .SetLastNumber(AttentionTypeIds.Enrollment, Resolve<IBusinessClock>().Today, TicketCode.MaxNumber);
            (await Fails(() => Issue(deskId, supervisor))).ShouldBe("TicketSequenceExhausted");
        }

        [Fact]
        public async Task Punto_con_turnos_pendientes_no_se_inactiva()
        {
            var deskId = await CreateDeskAsync();
            await AssignAsync(deskId, await CreateUserAsync());
            await Issue(deskId, await CreateUserAsync(StaticRoleNames.Tenants.Supervisor));

            (await Fails(() => WithUnitOfWorkAsync(async () =>
            {
                var manager = Resolve<FrontDeskManager>();
                await manager.DeactivateAsync(await manager.GetWithAdvisorsAsync(deskId));
            }))).ShouldBe("DeskInUse");
        }

        [Fact]
        public async Task Atender_exige_sesion_de_punto_y_una_atencion_a_la_vez()
        {
            var (deskId, advisorId) = await CreateDeskWithOpenSessionAsync();
            var supervisor = await CreateUserAsync(StaticRoleNames.Tenants.Supervisor);
            var ticket = await Issue(deskId, supervisor);
            var other = await Issue(deskId, supervisor);
            var memberId = await CreateMemberAsync();
            var manager = Resolve<AttentionManager>();

            var outsider = await CreateUserAsync();
            (await Fails(() => WithUnitOfWorkAsync(() => manager.StartAsync(ticket.Id, outsider)))).ShouldBe("DeskSessionRequired");

            var attention = await InUowAsync(() => manager.StartAsync(ticket.Id, advisorId));
            (await Fails(() => WithUnitOfWorkAsync(() => manager.StartAsync(other.Id, advisorId)))).ShouldBe("AdvisorHasAttentionInProgress");

            await InUowAsync(() => manager.IdentifyMemberAsync(ticket.Id, attention.Id, advisorId, memberId));
            await InUowAsync(() => manager.CompleteAsync(ticket.Id, attention.Id, advisorId));
            var process = await InUowAsync(() => manager.AddProcessAsync(ticket.Id, AttentionTypeIds.Payment, advisorId));

            process.MemberId.ShouldBe(memberId);
            var stored = await InUowAsync(() => Resolve<TicketManager>().GetWithAttentionsAsync(ticket.Id));
            stored.GetStatus().ShouldBe(TicketStatus.InProgress);
            stored.Attentions.Count.ShouldBe(2);
        }

        [Fact]
        public async Task Sesion_abandonada_no_permite_operar()
        {
            var (deskId, advisorId) = await CreateDeskWithOpenSessionAsync();
            await InUowAsync(async () =>
            {
                var repo = Resolve<IRepository<DeskSession>>();
                var open = await repo.FirstOrDefaultAsync(s => s.UserId == advisorId && s.EndTime == null);
                await repo.DeleteAsync(open.Id); // no se borra en producción; aquí sólo para sustituirla por una vieja
                await SaveAsync();
            });
            await InUowAsync(() => Resolve<IRepository<DeskSession>>().InsertAsync(DeskSession.Open(deskId, advisorId, Clock.Now.AddMinutes(-16))));

            (await Fails(() => InUowAsync(() => Resolve<DeskSessionManager>().HeartbeatAsync(advisorId)))).ShouldBe("DeskSessionClosed");
        }

        [Fact]
        public async Task Reasignar_y_anular_turnos_pendientes()
        {
            var (deskId, advisorId) = await CreateDeskWithOpenSessionAsync();
            var (otherDesk, _) = await CreateDeskWithOpenSessionAsync();
            var supervisor = await CreateUserAsync(StaticRoleNames.Tenants.Supervisor);
            var manager = Resolve<TicketManager>();

            var ticket = await Issue(deskId, supervisor);
            (await InUowAsync(() => manager.ReassignAsync(ticket.Id, otherDesk))).DeskId.ShouldBe(otherDesk);
            (await InUowAsync(() => manager.AnnulAsync(ticket.Id, null))).GetStatus().ShouldBe(TicketStatus.Annulled);

            var started = await Issue(deskId, supervisor);
            await InUowAsync(() => Resolve<AttentionManager>().StartAsync(started.Id, advisorId));
            (await Fails(() => InUowAsync(() => manager.ReassignAsync(started.Id, otherDesk)))).ShouldBe("TicketNotPending");
            (await Fails(() => InUowAsync(() => manager.AnnulAsync(started.Id, null)))).ShouldBe("TicketNotPending");
        }

        [Fact]
        public async Task Finalizar_exige_socio_y_el_asesor_anula_con_motivo()
        {
            var (deskId, advisorId) = await CreateDeskWithOpenSessionAsync();
            var ticket = await Issue(deskId, await CreateUserAsync(StaticRoleNames.Tenants.Supervisor));
            var manager = Resolve<AttentionManager>();
            var attention = await InUowAsync(() => manager.StartAsync(ticket.Id, advisorId));

            (await Fails(() => InUowAsync(() => manager.CompleteAsync(ticket.Id, attention.Id, advisorId)))).ShouldBe("MemberRequiredToComplete");
            (await Fails(() => InUowAsync(() => manager.AnnulAsync(ticket.Id, attention.Id, advisorId, " ")))).ShouldBe("AnnulmentReasonRequired");

            await InUowAsync(() => manager.AnnulAsync(ticket.Id, attention.Id, advisorId, "No se presentó"));
            (await InUowAsync(() => Resolve<TicketManager>().GetWithAttentionsAsync(ticket.Id))).GetStatus().ShouldBe(TicketStatus.Annulled);
        }

        [Fact]
        public async Task Eliminar_un_punto_borra_sus_asignaciones()
        {
            var deskId = await CreateDeskAsync();
            var advisorId = await CreateUserAsync();
            await AssignAsync(deskId, advisorId);

            await InUowAsync(() => Resolve<FrontDeskManager>().DeleteAsync(deskId));

            (await InUowAsync(() => Resolve<IRepository<UserDesk>>().CountAsync(ud => ud.UserId == advisorId))).ShouldBe(0);
            await AssignAsync(await CreateDeskAsync(), advisorId); // puede asignarse a otro punto
        }

        private Task<Ticket> Issue(int deskId, long supervisorId) =>
            InUowAsync(() => Resolve<TicketManager>().IssueAsync(deskId, AttentionTypeIds.Enrollment, supervisorId));

        private static async Task<string> Fails(Func<Task> action) =>
            (await Should.ThrowAsync<BusinessRuleException>(action)).Key;
    }
}
