using System.Collections.Generic;
using Abp.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace StarterKit.Project.Configuration
{
    /// <summary>
    /// Valores SMTP tomados de la sección <c>Smtp</c> de la configuración (variables <c>Smtp__*</c>).
    /// Sólo incluye lo que viene definido; el resto se queda con lo guardado en la BD o el valor por defecto de ABP.
    /// El objeto nunca se escribe en logs (contiene la contraseña).
    /// </summary>
    public class SmtpSettingOverrides
    {
        public SmtpSettingOverrides(IReadOnlyDictionary<string, string> values)
        {
            Values = values;
        }

        /// <summary>Nombre del setting de ABP → valor.</summary>
        public IReadOnlyDictionary<string, string> Values { get; }

        public static SmtpSettingOverrides FromConfiguration(IConfiguration configuration)
        {
            var values = new Dictionary<string, string>();

            void Map(string key, string settingName)
            {
                var value = configuration["Smtp:" + key];
                if (!string.IsNullOrWhiteSpace(value))
                {
                    values[settingName] = value.Trim();
                }
            }

            Map("Host", EmailSettingNames.Smtp.Host);
            Map("Port", EmailSettingNames.Smtp.Port);
            Map("UserName", EmailSettingNames.Smtp.UserName);
            Map("Password", EmailSettingNames.Smtp.Password);
            Map("EnableSsl", EmailSettingNames.Smtp.EnableSsl);
            Map("DefaultFromAddress", EmailSettingNames.DefaultFromAddress);
            Map("DefaultFromDisplayName", EmailSettingNames.DefaultFromDisplayName);

            // Con credenciales se usan; sin ellas (Mailpit) se envía anónimo.
            if (values.Count > 0)
            {
                values[EmailSettingNames.Smtp.UseDefaultCredentials] =
                    values.ContainsKey(EmailSettingNames.Smtp.UserName) ? "false" : "true";
            }

            return new SmtpSettingOverrides(values);
        }
    }
}
