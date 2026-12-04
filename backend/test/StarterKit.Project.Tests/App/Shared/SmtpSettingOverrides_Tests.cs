using System.Collections.Generic;
using Abp.Net.Mail;
using Microsoft.Extensions.Configuration;
using Shouldly;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.Configuration;
using Xunit;

namespace StarterKit.Project.Tests.App.Shared
{
    public class SmtpSettingOverrides_Tests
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
