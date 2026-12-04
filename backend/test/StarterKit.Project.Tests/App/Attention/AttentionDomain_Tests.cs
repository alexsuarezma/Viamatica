using System;
using System.Linq;
using Shouldly;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Shared.Domain;
using Xunit;

namespace StarterKit.Project.Tests.App.Attention
{
    public class AttentionDomain_Tests
    {
        private static readonly DateTime Now = new(2026, 12, 4, 15, 0, 0, DateTimeKind.Utc);
        private static readonly DateOnly Today = new(2026, 12, 4);

        private const long Supervisor = 10;
        private const long Advisor = 20;
        private const long OtherAdvisor = 21;

        [Fact]
        public void Punto_admite_hasta_2_asesores_activos()
        {
            var desk = Desk();
            desk.AssignAdvisor(Advisor, activeAdvisorCount: 0, Now);
            desk.AssignAdvisor(OtherAdvisor, activeAdvisorCount: 1, Now.AddMinutes(1));

            desk.UserDesks.Count.ShouldBe(2);
            desk.LastAssignmentTime.ShouldBe(Now.AddMinutes(1));
            Should.Throw<BusinessRuleException>(() => desk.AssignAdvisor(22, activeAdvisorCount: 2, Now))
                .Key.ShouldBe("DeskMaxAdvisorsReached");
        }

        [Fact]
        public void Un_asesor_inactivo_asignado_no_ocupa_cupo()
        {
            // Dos asignados, pero sólo uno ACT: el manager pasa activeAdvisorCount = 1.
            var desk = Desk();
            desk.AssignAdvisor(Advisor, 0, Now);
            desk.AssignAdvisor(OtherAdvisor, 1, Now);
            desk.AssignAdvisor(22, activeAdvisorCount: 1, Now);
            desk.UserDesks.Count.ShouldBe(3);
        }

        [Fact]
        public void No_se_asigna_dos_veces_ni_a_punto_inactivo()
        {
            var desk = Desk();
            desk.AssignAdvisor(Advisor, 0, Now);
            Should.Throw<BusinessRuleException>(() => desk.AssignAdvisor(Advisor, 1, Now)).Key.ShouldBe("AdvisorAlreadyAssigned");

            desk.Deactivate();
            Should.Throw<BusinessRuleException>(() => desk.AssignAdvisor(OtherAdvisor, 1, Now)).Key.ShouldBe("DeskInactive");
        }

        [Fact]
        public void Desasignar_toca_la_raiz()
        {
            var desk = Desk();
            desk.AssignAdvisor(Advisor, 0, Now);
            desk.UnassignAdvisor(Advisor, Now.AddHours(1));

            desk.UserDesks.ShouldBeEmpty();
            desk.LastAssignmentTime.ShouldBe(Now.AddHours(1));
            Should.Throw<BusinessRuleException>(() => desk.UnassignAdvisor(Advisor, Now)).Key.ShouldBe("AdvisorNotAssignedToDesk");
        }

        [Fact]
        public void Sesion_de_punto_abandonada_a_los_15_minutos()
        {
            var session = DeskSession.Open(1, Advisor, Now);
            session.IsAbandoned(Now.AddMinutes(15)).ShouldBeFalse();
            session.IsAbandoned(Now.AddMinutes(15).AddSeconds(1)).ShouldBeTrue();

            session.Heartbeat(Now.AddMinutes(10));
            session.IsAbandoned(Now.AddMinutes(20)).ShouldBeFalse();
        }

        [Fact]
        public void Sesion_cerrada_no_acepta_heartbeat_y_conserva_el_primer_cierre()
        {
            var session = DeskSession.Open(1, Advisor, Now);
            session.Close(Now.AddMinutes(5), DeskSessionEndReasons.Logout);
            session.Close(Now.AddMinutes(6), DeskSessionEndReasons.Forced);

            session.EndReason.ShouldBe(DeskSessionEndReasons.Logout);
            session.EndTime.ShouldBe(Now.AddMinutes(5));
            Should.Throw<BusinessRuleException>(() => session.Heartbeat(Now.AddMinutes(7))).Key.ShouldBe("DeskSessionClosed");
            Should.Throw<ArgumentException>(() => session.Close(Now, "XXX"));
        }

        [Fact]
        public void Emitir_turno_crea_atencion_pendiente()
        {
            var ticket = Issue();

            ticket.Code.ShouldBe("INS0001");
            ticket.AttentionTypeId.ShouldBe(AttentionTypeIds.Enrollment);
            ticket.Attentions.Single().IsPending.ShouldBeTrue();
            ticket.GetStatus().ShouldBe(TicketStatus.Pending);
        }

        [Fact]
        public void Reasignar_y_anular_solo_pendiente()
        {
            var ticket = Issue();
            ticket.Reassign(2);
            ticket.DeskId.ShouldBe(2);

            var started = Issue();
            started.StartAttention(Advisor, Now);
            Should.Throw<BusinessRuleException>(() => started.Reassign(3)).Key.ShouldBe("TicketNotPending");
            Should.Throw<BusinessRuleException>(() => started.Annul(null, Now)).Key.ShouldBe("TicketNotPending");

            ticket.Annul(null, Now);
            ticket.GetStatus().ShouldBe(TicketStatus.Annulled);
        }

        [Fact]
        public void Flujo_completo_tomar_identificar_finalizar_y_agregar_proceso()
        {
            var ticket = Issue();
            var first = ticket.StartAttention(Advisor, Now);
            first.Id = 1;
            ticket.GetStatus().ShouldBe(TicketStatus.InProgress);

            Should.Throw<BusinessRuleException>(() => ticket.CompleteAttention(1, Advisor, Now))
                .Key.ShouldBe("MemberRequiredToComplete");
            Should.Throw<BusinessRuleException>(() => ticket.IdentifyMember(1, OtherAdvisor, 5))
                .Key.ShouldBe("AttentionNotInProgress");

            ticket.IdentifyMember(1, Advisor, 5);
            ticket.CompleteAttention(1, Advisor, Now.AddMinutes(10));
            ticket.GetStatus().ShouldBe(TicketStatus.Finished);

            Should.Throw<BusinessRuleException>(() => ticket.AddProcess(AttentionTypeIds.Payment, OtherAdvisor, Now))
                .Key.ShouldBe("AttentionProcessNotAllowed");

            var second = ticket.AddProcess(AttentionTypeIds.Payment, Advisor, Now.AddMinutes(11));
            second.Id = 2;
            second.MemberId.ShouldBe(5);
            second.IsInProgress.ShouldBeTrue();
            Should.Throw<BusinessRuleException>(() => ticket.AddProcess(AttentionTypeIds.Payment, Advisor, Now))
                .Key.ShouldBe("AttentionProcessNotAllowed");
        }

        [Fact]
        public void Asesor_anula_con_motivo()
        {
            var ticket = Issue();
            var attention = ticket.StartAttention(Advisor, Now);
            attention.Id = 1;

            Should.Throw<BusinessRuleException>(() => ticket.AnnulAttention(1, Advisor, "", Now)).Key.ShouldBe("AnnulmentReasonRequired");
            ticket.AnnulAttention(1, Advisor, "No se presentó", Now);

            attention.IsAnnulled.ShouldBeTrue();
            attention.AnnulmentReason.ShouldBe("No se presentó");
            ticket.GetStatus().ShouldBe(TicketStatus.Annulled);
            Should.Throw<BusinessRuleException>(() => ticket.AnnulAttention(1, Advisor, "otra", Now)).Key.ShouldBe("AttentionNotInProgress");
            Should.Throw<BusinessRuleException>(() => ticket.CompleteAttention(1, Advisor, Now)).Key.ShouldBe("AttentionNotInProgress");
        }

        [Fact]
        public void Turno_sin_atenciones_cargadas_no_se_opera()
        {
            // Simula un Ticket materializado por EF sin Include(Attentions).
            var ticket = (Ticket)Activator.CreateInstance(typeof(Ticket), nonPublic: true);

            Should.Throw<InvalidOperationException>(() => ticket.GetStatus());
            Should.Throw<InvalidOperationException>(() => ticket.Reassign(2));
            Should.Throw<InvalidOperationException>(() => ticket.Annul(null, Now));
        }

        [Fact]
        public void No_se_toma_un_turno_en_atencion()
        {
            var ticket = Issue();
            ticket.StartAttention(Advisor, Now);
            Should.Throw<BusinessRuleException>(() => ticket.StartAttention(OtherAdvisor, Now)).Key.ShouldBe("TicketNotPending");
        }

        private static FrontDesk Desk()
        {
            var desk = FrontDesk.Create("Punto de atención 1");
            desk.Id = 1;
            return desk;
        }

        private static Ticket Issue()
        {
            return Ticket.Issue(TicketCode.From(AttentionTypeIds.Enrollment, 1), 1, Supervisor, Today, Now);
        }
    }
}
