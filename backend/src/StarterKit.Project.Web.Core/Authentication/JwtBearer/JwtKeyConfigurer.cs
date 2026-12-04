using System;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace StarterKit.Project.Authentication.JwtBearer
{
    /// <summary>
    /// Construye y valida las claves del JWT: firma (HS256, <c>SecurityKey</c>) y cifrado (A256KW,
    /// <c>EncryptionKey</c>). Falla al arrancar con un mensaje claro, sin revelar los valores.
    /// </summary>
    public static class JwtKeyConfigurer
    {
        public const string SecurityKeyConfigKey = "Authentication:JwtBearer:SecurityKey";
        public const string EncryptionKeyConfigKey = "Authentication:JwtBearer:EncryptionKey";
        public const string ExpirationMinutesConfigKey = "Authentication:JwtBearer:ExpirationMinutes";
        public const int MinSecurityKeyBytes = 32;
        public const int EncryptionKeyBytes = 32;
        public const int DefaultExpirationMinutes = 60;

        public static SymmetricSecurityKey GetSigningKey(IConfiguration configuration)
        {
            var value = configuration[SecurityKeyConfigKey];
            if (string.IsNullOrWhiteSpace(value) || value.StartsWith("<", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Falta la configuración '{SecurityKeyConfigKey}' (variable de entorno Authentication__JwtBearer__SecurityKey).");
            }

            var bytes = Encoding.UTF8.GetBytes(value);
            if (bytes.Length < MinSecurityKeyBytes)
            {
                throw new InvalidOperationException(
                    $"'{SecurityKeyConfigKey}' debe tener al menos {MinSecurityKeyBytes} bytes (tiene {bytes.Length}).");
            }

            return new SymmetricSecurityKey(bytes);
        }

        public static SymmetricSecurityKey GetEncryptionKey(IConfiguration configuration)
        {
            var value = configuration[EncryptionKeyConfigKey];
            if (string.IsNullOrWhiteSpace(value) || value.StartsWith("<", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Falta la configuración '{EncryptionKeyConfigKey}' (variable de entorno Authentication__JwtBearer__EncryptionKey). " +
                    "Debe ser de 32 bytes en base64 (por ejemplo: openssl rand -base64 32).");
            }

            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(value.Trim());
            }
            catch (FormatException)
            {
                throw new InvalidOperationException(
                    $"'{EncryptionKeyConfigKey}' debe estar codificada en base64 (32 bytes).");
            }

            if (bytes.Length != EncryptionKeyBytes)
            {
                throw new InvalidOperationException(
                    $"'{EncryptionKeyConfigKey}' debe decodificar a exactamente {EncryptionKeyBytes} bytes (decodifica a {bytes.Length}).");
            }

            return new SymmetricSecurityKey(bytes);
        }

        public static TimeSpan GetExpiration(IConfiguration configuration)
        {
            var minutes = configuration.GetValue<int?>(ExpirationMinutesConfigKey) ?? DefaultExpirationMinutes;
            if (minutes <= 0)
            {
                minutes = DefaultExpirationMinutes;
            }

            return TimeSpan.FromMinutes(minutes);
        }
    }
}
