using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shouldly;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Authorization.Roles;
using Xunit;

namespace StarterKit.Project.IntegrationTests
{
    /// <summary>F2-06: reglas que sólo garantiza la BD real (funciones SQL, únicos parciales, xmin, cifrado en reposo).</summary>
    [Collection(PostgresCollection.Name)]
    public class Database_Tests
    {
        private readonly PostgresFixture _db;

        public Database_Tests(PostgresFixture db)
        {
            _db = db;
        }

        [Fact]
        public async Task Codigos_de_turno_concurrentes_no_se_repiten()
        {
            var date = new DateOnly(2030, 1, 15);
            var codes = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => NextCodeAsync(AttentionTypeIds.Enrollment, date)));

            codes.Distinct().Count().ShouldBe(20);
            codes.Max().ShouldBe("INS0020");
        }

        [Fact]
        public async Task El_codigo_se_reinicia_cada_dia_y_por_tipo()
        {
            (await NextCodeAsync(AttentionTypeIds.Payment, new DateOnly(2030, 2, 1))).ShouldBe("PAG0001");
            (await NextCodeAsync(AttentionTypeIds.Payment, new DateOnly(2030, 2, 1))).ShouldBe("PAG0002");
            (await NextCodeAsync(AttentionTypeIds.Payment, new DateOnly(2030, 2, 2))).ShouldBe("PAG0001");
            (await NextCodeAsync(AttentionTypeIds.Cancellation, new DateOnly(2030, 2, 1))).ShouldBe("CAN0001");
        }

        [Fact]
        public async Task Secuencia_agotada_lanza_el_error_de_negocio()
        {
            var date = new DateOnly(2030, 3, 1);
            await using (var connection = await _db.OpenConnectionAsync())
            await using (var insert = new NpgsqlCommand(
                "INSERT INTO \"TicketSequences\" (\"AttentionTypeId\", \"BusinessDate\", \"LastNumber\") VALUES ('CPL', @d, 9999)", connection))
            {
                insert.Parameters.AddWithValue("d", date);
                await insert.ExecuteNonQueryAsync();
            }

            var ex = await Should.ThrowAsync<PostgresException>(() => NextCodeAsync(AttentionTypeIds.PlanChange, date));
            ex.SqlState.ShouldBe("P0001");
            ex.MessageText.ShouldBe("TICKET_SEQUENCE_EXHAUSTED");
        }

        [Fact]
        public async Task Un_punto_no_admite_dos_sesiones_abiertas()
        {
            var deskId = await CreateDeskAsync();
            var first = await _db.CreateUserAsync(StaticRoleNames.Tenants.Advisor);
            var second = await _db.CreateUserAsync(StaticRoleNames.Tenants.Advisor);

            await using (var context = _db.CreateContext())
            {
                context.DeskSessions.Add(DeskSession.Open(deskId, first, DateTime.UtcNow));
                await context.SaveChangesAsync();
            }

            await using (var context = _db.CreateContext())
            {
                context.DeskSessions.Add(DeskSession.Open(deskId, second, DateTime.UtcNow));
                await Should.ThrowAsync<DbUpdateException>(() => context.SaveChangesAsync());
            }
        }

        [Fact]
        public async Task Dos_asignaciones_simultaneas_al_mismo_punto_chocan_por_xmin()
        {
            var deskId = await CreateDeskAsync();
            var first = await _db.CreateUserAsync(StaticRoleNames.Tenants.Advisor);
            var second = await _db.CreateUserAsync(StaticRoleNames.Tenants.Advisor);

            await using var context1 = _db.CreateContext();
            await using var context2 = _db.CreateContext();
            var desk1 = await context1.FrontDesks.Include(d => d.UserDesks).SingleAsync(d => d.Id == deskId);
            var desk2 = await context2.FrontDesks.Include(d => d.UserDesks).SingleAsync(d => d.Id == deskId);

            // Ambos ven 1 asesor ACT de cupo libre; sólo uno puede ganar.
            desk1.AssignAdvisor(first, activeAdvisorCount: 1, DateTime.UtcNow);
            desk2.AssignAdvisor(second, activeAdvisorCount: 1, DateTime.UtcNow);
            await context1.SaveChangesAsync();
            // ABP envuelve DbUpdateConcurrencyException; FrontDeskManager la traduce a DeskConcurrentModification.
            await Should.ThrowAsync<Abp.Domain.Uow.AbpDbConcurrencyException>(() => context2.SaveChangesAsync());
        }

        [Fact]
        public async Task Un_socio_no_tiene_dos_membresias_vigentes()
        {
            var memberId = await CreateMemberAsync();
            await using var context = _db.CreateContext();
            var plan = Plan.Create("Plan IT " + PostgresFixture.NextNumber(), null, 1, 30m);
            context.Plans.Add(plan);
            await context.SaveChangesAsync();
            var cash = await context.PaymentMethods.SingleAsync(m => m.Id == PaymentMethodIds.Cash);
            var today = new DateOnly(2030, 4, 1);

            context.Memberships.Add(Membership.Enroll(memberId, plan, cash, today));
            await context.SaveChangesAsync();
            context.Memberships.Add(Membership.Enroll(memberId, plan, cash, today));
            await Should.ThrowAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        [Fact]
        public async Task Identificacion_y_correo_se_guardan_cifrados()
        {
            var memberId = await CreateMemberAsync();
            var userId = await _db.CreateUserAsync(StaticRoleNames.Tenants.Supervisor);

            await using var connection = await _db.OpenConnectionAsync();
            var member = await ReadRowAsync(connection, "SELECT \"Identification\", \"Email\" FROM \"Members\" WHERE \"Id\" = @id", memberId);
            var user = await ReadRowAsync(connection, "SELECT \"Identification\", \"EmailAddress\" FROM \"Users\" WHERE \"Id\" = @id", userId);

            member.Concat(user).ShouldAllBe(v => v.StartsWith("enc:v1:"));

            // La búsqueda por igualdad sigue funcionando sobre la columna cifrada.
            await using var context = _db.CreateContext();
            var stored = await context.Members.SingleAsync(m => m.Id == memberId);
            (await context.Members.CountAsync(m => m.Identification == stored.Identification)).ShouldBe(1);
        }

        [Fact]
        public async Task El_menu_depende_del_rol()
        {
            var admin = await MenuOfAsync(await _db.GetAdminUserIdAsync());
            var advisor = await MenuOfAsync(await _db.CreateUserAsync(StaticRoleNames.Tenants.Advisor));

            admin.ShouldContain("Menu.Dashboard");
            admin.ShouldContain("Menu.FrontDesks");
            admin.ShouldNotContain("Menu.Tickets");
            admin.ShouldNotContain("Menu.Members");
            advisor.ShouldContain("Menu.MemberService");
            advisor.ShouldContain("Menu.Members");
            advisor.ShouldContain("Menu.Attention"); // grupo padre del ítem visible
            advisor.ShouldNotContain("Menu.Dashboard");
        }

        [Fact]
        public async Task Las_sesiones_de_punto_abandonadas_se_cierran_en_UTC()
        {
            var staleDesk = await CreateDeskAsync();
            var freshDesk = await CreateDeskAsync();
            var stale = await _db.CreateUserAsync(StaticRoleNames.Tenants.Advisor);
            var fresh = await _db.CreateUserAsync(StaticRoleNames.Tenants.Advisor);
            await using (var context = _db.CreateContext())
            {
                context.DeskSessions.Add(DeskSession.Open(staleDesk, stale, DateTime.UtcNow.AddMinutes(-30)));
                context.DeskSessions.Add(DeskSession.Open(freshDesk, fresh, DateTime.UtcNow));
                await context.SaveChangesAsync();
            }

            await using (var connection = await _db.OpenConnectionAsync())
            await using (var call = new NpgsqlCommand("CALL sp_close_stale_desk_sessions(15)", connection))
            {
                await call.ExecuteNonQueryAsync();
            }

            await using var check = _db.CreateContext();
            (await check.DeskSessions.SingleAsync(s => s.UserId == stale)).EndReason.ShouldBe(DeskSessionEndReasons.Abandoned);
            (await check.DeskSessions.SingleAsync(s => s.UserId == fresh)).EndTime.ShouldBeNull();
        }

        private async Task<string> NextCodeAsync(string attentionTypeId, DateOnly date)
        {
            await using var connection = await _db.OpenConnectionAsync();
            await using var command = new NpgsqlCommand("SELECT fn_ticket_next_code(@t, @d)", connection);
            command.Parameters.AddWithValue("t", attentionTypeId);
            command.Parameters.AddWithValue("d", date);
            return (string)await command.ExecuteScalarAsync();
        }

        private async Task<List<string>> MenuOfAsync(long userId)
        {
            await using var connection = await _db.OpenConnectionAsync();
            await using var command = new NpgsqlCommand("SELECT name FROM fn_menu_by_user(@u)", connection);
            command.Parameters.AddWithValue("u", userId);
            var names = new List<string>();
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                names.Add(reader.GetString(0));
            }

            return names;
        }

        private async Task<int> CreateDeskAsync()
        {
            await using var context = _db.CreateContext();
            var desk = FrontDesk.Create("Punto IT " + PostgresFixture.NextNumber());
            context.FrontDesks.Add(desk);
            await context.SaveChangesAsync();
            return desk.Id;
        }

        private async Task<int> CreateMemberAsync()
        {
            await using var context = _db.CreateContext();
            var member = Member.Register(
                "Socio", "Integración", Identification.Create("17" + PostgresFixture.NextNumber().ToString("D8")),
                new DateOnly(1995, 5, 5), "socio.it@correo.com", MobilePhone.Create("0991234567"),
                "Av. Amazonas 123 y Naciones Unidas", EmergencyContact.Create("Contacto", MobilePhone.Create("0987654321")),
                new DateOnly(2030, 1, 1));
            context.Members.Add(member);
            await context.SaveChangesAsync();
            return member.Id;
        }

        private static async Task<string[]> ReadRowAsync(NpgsqlConnection connection, string sql, long id)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);
            await using var reader = await command.ExecuteReaderAsync();
            (await reader.ReadAsync()).ShouldBeTrue();
            return new[] { reader.GetString(0), reader.GetString(1) };
        }
    }
}
