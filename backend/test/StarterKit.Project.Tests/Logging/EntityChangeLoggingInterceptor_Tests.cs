using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Uow;
using Abp.Runtime.Session;
using Abp.Configuration;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Shouldly;
using StarterKit.Project.App.Shared.Logging;
using StarterKit.Project.Authorization.Users;
using StarterKit.Project.EntityFrameworkCore;
using StarterKit.Project.EntityFrameworkCore.Logging;
using Xunit;

namespace StarterKit.Project.Tests.Logging
{
    public class EntityChangeLoggingInterceptor_Tests
    {
        private const string SecretEmail = "secreto.persona@example.com";

        private readonly List<LogEvent> _events = new();
        private readonly ProjectDbContext _db;
        private readonly ICurrentUnitOfWorkProvider _uowProvider = Substitute.For<ICurrentUnitOfWorkProvider>();

        public EntityChangeLoggingInterceptor_Tests()
        {
            var session = Substitute.For<IAbpSession>();
            session.UserId.Returns(7L);
            session.TenantId.Returns(1);

            _uowProvider.Current.Returns((IUnitOfWork)null); // sin UoW: escritura inmediata
            var logger = new LoggerConfiguration().WriteTo.Sink(new ListSink(_events)).CreateLogger();
            var options = new DbContextOptionsBuilder<ProjectDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .AddInterceptors(new EntityChangeLoggingInterceptor(session, _uowProvider, logger))
                .Options;

            _db = new ProjectDbContext(options);
        }

        private static User NewUser()
        {
            var user = new User
            {
                TenantId = 1,
                UserName = "usuario.prueba",
                Name = "Prueba",
                Surname = "Uno",
                EmailAddress = SecretEmail,
                Password = "hash-secreto-no-loguear"
            };
            user.SetNormalizedNames();
            return user;
        }

        private static string Render(LogEvent logEvent) =>
            logEvent.RenderMessage() + " " + string.Join(" ", logEvent.Properties.Select(p => p.Key + "=" + p.Value));

        private static bool Is(LogEvent e, string action) =>
            e.Properties["Action"].ToString() == "\"" + action + "\"" && e.Properties["EntityType"].ToString() == "\"User\"";

        [Fact]
        public async Task Create_registra_evento_Audit_sin_valores_sensibles()
        {
            _db.Users.Add(NewUser());
            await _db.SaveChangesAsync();

            var evt = _events.Single(e => Is(e, "Create"));
            evt.Properties["LogCategory"].ToString().ShouldBe("\"Audit\"");
            evt.Level.ShouldBe(LogEventLevel.Information);
            evt.Properties["UserId"].ToString().ShouldBe("7");

            var rendered = string.Join("\n", _events.Select(Render));
            rendered.ShouldNotContain(SecretEmail);
            rendered.ShouldNotContain("hash-secreto-no-loguear");
            rendered.ShouldNotContain(SecretEmail.ToUpperInvariant());

            // Los nombres sí aparecen, los valores no sensibles también.
            rendered.ShouldContain("EmailAddress");
            rendered.ShouldContain("usuario.prueba");
        }

        [Fact]
        public async Task Update_registra_solo_propiedades_modificadas()
        {
            var user = NewUser();
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            _events.Clear();

            user.Name = "Cambiado";
            await _db.SaveChangesAsync();

            var evt = _events.Single();
            Is(evt, "Update").ShouldBeTrue();
            var rendered = Render(evt);
            rendered.ShouldContain("Cambiado");
            rendered.ShouldNotContain(SecretEmail);
        }

        [Fact]
        public async Task Socio_sin_identificacion_correo_ni_telefonos_en_el_log()
        {
            _db.Members.Add(StarterKit.Project.App.Members.Members.Member.Register(
                "Ana", "Pérez",
                StarterKit.Project.App.Shared.ValueObjects.Identification.Create("0912345678"),
                new DateOnly(2000, 1, 1), SecretEmail,
                StarterKit.Project.App.Shared.ValueObjects.MobilePhone.Create("0991234567"),
                "Av. 9 de Octubre 123 y Malecón",
                StarterKit.Project.App.Members.Members.EmergencyContact.Create(
                    "Contacto Secreto", StarterKit.Project.App.Shared.ValueObjects.MobilePhone.Create("0987654321")),
                new DateOnly(2026, 12, 4)));
            await _db.SaveChangesAsync();

            var rendered = string.Join("\n", _events.Select(Render));
            rendered.ShouldContain("Member");
            rendered.ShouldContain("Ana");
            rendered.ShouldNotContain("0912345678");
            rendered.ShouldNotContain(SecretEmail);
            rendered.ShouldNotContain("0991234567");
            rendered.ShouldNotContain("0987654321");
            rendered.ShouldNotContain("Contacto Secreto");
        }

        [Fact]
        public async Task Borrado_logico_se_registra_como_Delete()
        {
            var user = NewUser();
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            _events.Clear();

            user.IsDeleted = true;
            await _db.SaveChangesAsync();

            Is(_events.Single(), "Delete").ShouldBeTrue();
        }

        [Fact]
        public async Task Sin_cambios_no_registra_nada()
        {
            await _db.SaveChangesAsync();
            _events.ShouldBeEmpty();
        }

        [Fact]
        public async Task Con_UoW_activa_los_eventos_se_escriben_solo_al_completar()
        {
            var uow = Substitute.For<IUnitOfWork>();
            _uowProvider.Current.Returns(uow);

            _db.Users.Add(NewUser());
            await _db.SaveChangesAsync();
            _events.ShouldBeEmpty(); // aún no hay commit

            uow.Completed += Raise.Event<EventHandler>(uow, EventArgs.Empty);
            _events.Count.ShouldBe(1);
            _events[0].Properties["LogCategory"].ToString().ShouldBe("\"Audit\"");
        }

        [Fact]
        public async Task Con_UoW_que_falla_no_se_registra_ningun_evento_Audit()
        {
            var uow = Substitute.For<IUnitOfWork>();
            _uowProvider.Current.Returns(uow);

            _db.Users.Add(NewUser());
            await _db.SaveChangesAsync();

            // La UoW falla (p. ej. UserFriendlyException) o se revierte: nunca se dispara Completed.
            uow.Failed += Raise.Event<EventHandler<UnitOfWorkFailedEventArgs>>(uow, new UnitOfWorkFailedEventArgs(new Exception("fallo")));
            uow.Disposed += Raise.Event<EventHandler>(uow, EventArgs.Empty);

            _events.Where(e => e.Properties.ContainsKey("LogCategory")).ShouldBeEmpty();
        }

        [Fact]
        public async Task Valor_de_Setting_sensible_segun_su_nombre_no_se_registra()
        {
            _db.Settings.Add(new Setting(1, null, "Abp.Net.Mail.Smtp.Password", "valor-smtp-secreto"));
            _db.Settings.Add(new Setting(1, null, "App.Visible.Setting", "valor-publico"));
            await _db.SaveChangesAsync();

            var rendered = string.Join(" ", _events.Select(Render));
            rendered.ShouldNotContain("valor-smtp-secreto");
            rendered.ShouldContain("valor-publico");
            rendered.ShouldContain("Abp.Net.Mail.Smtp.Password");
        }

        private class ListSink : ILogEventSink
        {
            private readonly List<LogEvent> _list;
            public ListSink(List<LogEvent> list) => _list = list;
            public void Emit(LogEvent logEvent) => _list.Add(logEvent);
        }
    }

    public class SensitiveDataDestructuringPolicy_Tests
    {
        private class Demo
        {
            public string UserName { get; set; } = "visible";
            public string Password { get; set; } = "clave-secreta";
            [SensitiveData] public string Codigo { get; set; } = "codigo-secreto";
        }

        [Fact]
        public void Enmascara_propiedades_sensibles()
        {
            var events = new List<LogEvent>();
            var logger = new LoggerConfiguration()
                .Destructure.With<SensitiveDataDestructuringPolicy>()
                .WriteTo.Sink(new CollectSink(events))
                .CreateLogger();

            logger.Information("Datos {@Demo}", new Demo());

            var text = events.Single().Properties["Demo"].ToString();
            text.ShouldContain("visible");
            text.ShouldContain(SensitiveDataRules.Mask);
            text.ShouldNotContain("clave-secreta");
            text.ShouldNotContain("codigo-secreto");
        }

        private class CollectSink : ILogEventSink
        {
            private readonly List<LogEvent> _list;
            public CollectSink(List<LogEvent> list) => _list = list;
            public void Emit(LogEvent logEvent) => _list.Add(logEvent);
        }
    }
}
