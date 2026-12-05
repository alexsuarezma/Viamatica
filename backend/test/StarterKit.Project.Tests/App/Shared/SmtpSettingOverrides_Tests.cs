using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Configuration;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.Net.Mail;
using Microsoft.Extensions.Configuration;
using Shouldly;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.Configuration;
using Xunit;

namespace StarterKit.Project.Tests.App.Shared
{
    public class SmtpSettingOverrides_Tests : ProjectTestBase
    {
        private static IConfiguration Config(Dictionary<string, string> values) =>
            new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        [Fact]
        public void Sin_configuracion_no_hay_overrides()
        {
            SmtpSettingOverrides.FromConfiguration(Config(new Dictionary<string, string>())).Values.ShouldBeEmpty();
        }

        [Fact]
        public void Mailpit_sin_credenciales_usa_credenciales_por_defecto()
        {
            var o = SmtpSettingOverrides.FromConfiguration(Config(new Dictionary<string, string>
            {
                ["Smtp:Host"] = "mailpit",
                ["Smtp:Port"] = "1025",
                ["Smtp:EnableSsl"] = "false",
                ["Smtp:UserName"] = ""
            }));

            o.Values[EmailSettingNames.Smtp.Host].ShouldBe("mailpit");
            o.Values[EmailSettingNames.Smtp.Port].ShouldBe("1025");
            o.Values[EmailSettingNames.Smtp.UseDefaultCredentials].ShouldBe("true");
            o.Values.ContainsKey(EmailSettingNames.Smtp.UserName).ShouldBeFalse();
        }

        [Fact]
        public void Con_usuario_desactiva_credenciales_por_defecto()
        {
            var o = SmtpSettingOverrides.FromConfiguration(Config(new Dictionary<string, string>
            {
                ["Smtp:Host"] = "smtp.example.com",
                ["Smtp:UserName"] = "u"
            }));

            o.Values[EmailSettingNames.Smtp.UseDefaultCredentials].ShouldBe("false");
        }

        [Fact]
        public async Task El_store_aplica_los_overrides_en_la_lista_de_aplicacion()
        {
            var overrides = SmtpSettingOverrides.FromConfiguration(Config(new Dictionary<string, string>
            {
                ["Smtp:Host"] = "mailpit",
                ["Smtp:DefaultFromAddress"] = "no-reply@gimnasio.local"
            }));
            var store = new ConfigurationSettingStore(
                Resolve<IRepository<Setting, long>>(), Resolve<IUnitOfWorkManager>(), overrides,
                Resolve<ISettingDefinitionManager>(), Resolve<ISettingEncryptionService>());

            // ABP carga los settings de aplicación con GetAllList(Async): ahí deben estar los overrides,
            // reemplazando el valor sembrado en la BD (DefaultFromAddress) sin duplicarlo.
            var all = await InUowAsync(() => store.GetAllListAsync(null, null));
            all.Single(s => s.Name == EmailSettingNames.Smtp.Host).Value.ShouldBe("mailpit");
            all.Single(s => s.Name == EmailSettingNames.DefaultFromAddress).Value.ShouldBe("no-reply@gimnasio.local");

            // Single-tenant: ABP lee los settings de aplicación del tenant Default; a nivel de usuario no aplica.
            var tenantLevel = await InUowAsync(() => store.GetAllListAsync(1, null));
            tenantLevel.Single(s => s.Name == EmailSettingNames.Smtp.Host).Value.ShouldBe("mailpit");
            var userLevel = await InUowAsync(() => store.GetAllListAsync(1, 1));
            userLevel.ShouldNotContain(s => s.Name == EmailSettingNames.Smtp.Host);
        }

        private async Task<T> InUowAsync<T>(System.Func<Task<T>> action)
        {
            using var uow = Resolve<IUnitOfWorkManager>().Begin();
            var result = await action();
            await uow.CompleteAsync();
            return result;
        }

        [Theory]
        [InlineData(null, "IssuedTime DESC")]
        [InlineData("", "IssuedTime DESC")]
        [InlineData("UserName asc", "UserName")]
        [InlineData("userName DESC", "UserName DESC")]
        [InlineData("IsActive; DROP TABLE x", "IssuedTime DESC")]
        [InlineData("Jti desc", "IssuedTime DESC")]
        public void ResolveSorting_solo_permite_lista_blanca(string input, string expected)
        {
            UserSessionAppService.ResolveSorting(input).ShouldBe(expected);
        }
    }
}
