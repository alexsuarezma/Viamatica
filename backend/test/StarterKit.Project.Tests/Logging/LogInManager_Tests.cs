using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Authorization.Users;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Shouldly;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Users;
using Xunit;

namespace StarterKit.Project.Tests.Logging
{
    /// <summary>
    /// Usa el Log.Logger estático (lo escribe LogInManager): la colección evita ejecución en paralelo
    /// con otras clases que también lo modifiquen.
    /// </summary>
    [Collection("SerilogStaticLogger")]
    public class LogInManager_Tests : ProjectTestBase
    {
        private const string UnknownInput = "inexistente.marcador@example.com";

        private readonly List<LogEvent> _events = new();
        private readonly LogInManager _logInManager;

        public LogInManager_Tests()
        {
            Log.Logger = new LoggerConfiguration().WriteTo.Sink(new ListSink(_events)).CreateLogger();
            _logInManager = Resolve<LogInManager>();
        }

        private List<LogEvent> SecurityEvents() =>
            _events.Where(e => e.Properties.TryGetValue("LogCategory", out var c) && c.ToString() == "\"Security\"").ToList();

        [Fact]
        public async Task Login_correcto_registra_Information_Security()
        {
            var result = await _logInManager.LoginAsync(StaticUserNames.Admin, TestAdminPassword);
            result.Result.ShouldBe(AbpLoginResultType.Success);

            var evt = SecurityEvents().Single();
            evt.Level.ShouldBe(LogEventLevel.Information);
            evt.Properties["UserName"].ToString().ShouldBe("\"" + StaticUserNames.Admin + "\"");
        }

        [Fact]
        public async Task Login_con_clave_incorrecta_registra_Warning_sin_la_clave()
        {
            const string wrongPassword = "Clave.Incorrecta99!";
            var result = await _logInManager.LoginAsync(StaticUserNames.Admin, wrongPassword);
            result.Result.ShouldBe(AbpLoginResultType.InvalidPassword);

            var evt = SecurityEvents().Single();
            evt.Level.ShouldBe(LogEventLevel.Warning);
            string.Join(" ", _events.Select(e => e.RenderMessage() + string.Join(" ", e.Properties.Values)))
                .ShouldNotContain(wrongPassword);
        }

        [Fact]
        public async Task Usuario_inexistente_nunca_registra_el_texto_ingresado()
        {
            var result = await _logInManager.LoginAsync(UnknownInput, "Cualquier.Clave1!");
            result.Result.ShouldBe(AbpLoginResultType.InvalidUserNameOrEmailAddress);

            var evt = SecurityEvents().Single();
            evt.Level.ShouldBe(LogEventLevel.Warning);
            string.Join(" ", _events.Select(e => e.RenderMessage() + string.Join(" ", e.Properties.Values)))
                .ShouldNotContain("inexistente.marcador");
        }

        private class ListSink : ILogEventSink
        {
            private readonly List<LogEvent> _list;
            public ListSink(List<LogEvent> list) => _list = list;
            public void Emit(LogEvent logEvent) => _list.Add(logEvent);
        }
    }
}
