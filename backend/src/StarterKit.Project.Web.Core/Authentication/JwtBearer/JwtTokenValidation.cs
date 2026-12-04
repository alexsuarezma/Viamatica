using System;
using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace StarterKit.Project.Authentication.JwtBearer
{
    /// <summary>
    /// Parámetros de validación del JWE y verificación de que el token recibido realmente venga cifrado
    /// (el handler acepta también un JWS plano firmado con la misma clave; aquí se rechaza).
    /// </summary>
    public static class JwtTokenValidation
    {
        /// <summary>Algoritmos permitidos: firma HS256 y cifrado A256KW + A256CBC-HS512.</summary>
        public static readonly string[] AllowedAlgorithms =
        {
            SecurityAlgorithms.HmacSha256,
            SecurityAlgorithms.Aes256KW,
            SecurityAlgorithms.Aes256CbcHmacSha512
        };

        public static TokenValidationParameters CreateParameters(IConfiguration configuration)
        {
            return new TokenValidationParameters
            {
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = JwtKeyConfigurer.GetSigningKey(configuration),

                // Clave con la que se descifra el JWE
                TokenDecryptionKey = JwtKeyConfigurer.GetEncryptionKey(configuration),
                ValidAlgorithms = AllowedAlgorithms,

                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role,

                ValidateIssuer = true,
                ValidIssuer = configuration["Authentication:JwtBearer:Issuer"],

                ValidateAudience = true,
                ValidAudience = configuration["Authentication:JwtBearer:Audience"],

                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
        }

        /// <summary>True si el token validado era un JWE (tiene token interno descifrado).</summary>
        public static bool IsEncrypted(SecurityToken token)
        {
            return token is JsonWebToken jwt && jwt.InnerToken != null;
        }
    }
}
