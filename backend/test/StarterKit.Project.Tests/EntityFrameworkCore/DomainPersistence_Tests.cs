using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Shared.ValueObjects;
using Xunit;

namespace StarterKit.Project.Tests.EntityFrameworkCore
{
    /// <summary>
    /// Mapeo EF de los agregados (F2-03): backing fields de las colecciones, VO con converter (incluido el cifrado),
    /// owned type del contacto de emergencia y borrado lógico de hijos. Índices, checks y el cifrado en reposo
    /// (<c>enc:v1:</c> en la columna) se prueban contra PostgreSQL (F2-06).
    /// </summary>
    public class DomainPersistence_Tests : ProjectTestBase
    {
        private static readonly DateTime Now = new(2026, 12, 4, 15, 0, 0, DateTimeKind.Utc);
        private static readonly DateOnly Today = new(2026, 12, 4);

        [Fact]
        public void Socio_se_guarda_y_se_busca_por_identificacion()
        {
            UsingDbContext(context =>
            {
                context.Members.Add(Member.Register(
                    "Ana", "Pérez", Identification.Create("0912345678"), Today.AddYears(-20), "ana@correo.com",
                    MobilePhone.Create("0991234567"), "Av. 9 de Octubre 123 y Malecón",
                    EmergencyContact.Create("María Pérez", MobilePhone.Create("0987654321")), Today));
                context.SaveChanges();
            });

            UsingDbContext(context =>
            {
                var identification = Identification.Create("0912345678");
                var member = context.Members.Single(m => m.Identification == identification);

                member.Phone.ShouldBe(MobilePhone.Create("0991234567"));
                member.EmergencyContact.Name.ShouldBe("María Pérez");
                member.EmergencyContact.Phone.Value.ShouldBe("0987654321");
                member.Email.ShouldBe("ana@correo.com");
                member.RegistrationDate.ShouldBe(Today);
            });
        }

        [Fact]
        public void Quitar_un_asesor_es_borrado_logico()
        {
            var deskId = UsingDbContext(context =>
            {
                var desk = FrontDesk.Create("Punto de atención 9");
                desk.AssignAdvisor(2, 0, Now);
                context.FrontDesks.Add(desk);
                context.SaveChanges();
                return desk.Id;
            });

            UsingDbContext(context =>
            {
                var desk = context.FrontDesks.Include(d => d.UserDesks).Single(d => d.Id == deskId);
                desk.UserDesks.Single().DeskId.ShouldBe(deskId);
                desk.UnassignAdvisor(2, Now.AddMinutes(5));
                context.SaveChanges();
            });

            UsingDbContext(context =>
            {
                // UsingDbContext corre sin UoW, así que ABP no aplica aquí el filtro de borrado lógico: se verifica la marca.
                context.UserDesks.IgnoreQueryFilters().Single(ud => ud.DeskId == deskId).IsDeleted.ShouldBeTrue();
            });
        }

        [Fact]
        public void Turno_con_atenciones_y_plan_con_beneficios()
        {
            var (ticketId, planId) = UsingDbContext(context =>
            {
                var ticket = Ticket.Issue(TicketCode.From(AttentionTypeIds.Enrollment, 7), 1, 2, Today, Now);
                ticket.StartAttention(3, Now);
                var plan = Plan.Create("Trimestral", null, 3, 75.50m);
                plan.AddBenefit("Duchas");
                plan.AddBenefit("Lockers");
                context.Tickets.Add(ticket);
                context.Plans.Add(plan);
                context.SaveChanges();
                return (ticket.Id, plan.Id);
            });

            UsingDbContext(context =>
            {
                var ticket = context.Tickets.Include(t => t.Attentions).Single(t => t.Id == ticketId);
                ticket.Code.ShouldBe("INS0007");
                ticket.Attentions.Single().TicketId.ShouldBe(ticketId);
                ticket.GetStatus().ShouldBe(TicketStatus.InProgress);

                var plan = context.Plans.Include(p => p.Benefits).Single(p => p.Id == planId);
                plan.Benefits.Select(b => b.Name).ShouldBe(new[] { "Duchas", "Lockers" }, ignoreOrder: true);
                plan.Price.ShouldBe(75.50m);
            });
        }
    }
}
