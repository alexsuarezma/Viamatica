using System;
using Abp.Configuration.Startup;
using Abp.Runtime.Security;
using Microsoft.Extensions.Configuration;

namespace StarterKit.Project.Configuration
{
    /// <summary>
    /// Aplica la frase de paso (App:PassPhrase, sobreescribible con App__PassPhrase) al cifrado
    /// de settings y a SimpleStringCipher. Falla al arrancar si no está configurada.
    /// </summary>
    public static class PassPhraseConfigurer
    {
        public const string ConfigKey = "App:PassPhrase";

        public static void Configure(IAbpStartupConfiguration configuration, IConfiguration appConfiguration)
        {
            var passPhrase = appConfiguration[ConfigKey];

            if (string.IsNullOrWhiteSpace(passPhrase) || passPhrase.StartsWith("<", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Falta la configuración 'App:PassPhrase' (variable de entorno App__PassPhrase). " +
                    "En desarrollo defínela en appsettings.Development.json; ver docs/operacion/configuracion.md.");
            }

            Apply(configuration, passPhrase);
        }

        public static void Apply(IAbpStartupConfiguration configuration, string passPhrase)
        {
            configuration.Settings.SettingEncryptionConfiguration.DefaultPassPhrase = passPhrase;
            SimpleStringCipher.DefaultPassPhrase = passPhrase;
        }
    }
}
