using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Abp.Runtime.Security;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.Authentication.JwtBearer;

namespace StarterKit.Project.Web.Host.Startup
{
    public static class AuthConfigurer
    {
        public static void Configure(IServiceCollection services, IConfiguration configuration)
        {
            if (bool.Parse(configuration["Authentication:JwtBearer:IsEnabled"]))
            {
                services.AddAuthentication(options => {
                    options.DefaultAuthenticateScheme = "JwtBearer";
                    options.DefaultChallengeScheme = "JwtBearer";
                }).AddJwtBearer("JwtBearer", options =>
                {
                    options.Audience = configuration["Authentication:JwtBearer:Audience"];

                    // El token es un JWE (firmado y cifrado): se valida con JsonWebTokenHandler.
                    // MapInboundClaims = false conserva los nombres de claim con que se emitieron
                    // (los URIs de ClaimTypes que ABP espera, más sub/jti).
                    options.MapInboundClaims = false;
                    options.UseSecurityTokenValidators = false;

                    options.TokenValidationParameters = JwtTokenValidation.CreateParameters(configuration);

                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = QueryStringTokenResolver,
                        OnTokenValidated = RejectRevokedSessionAsync
                    };
                });
            }
        }

        /* Rechaza (401) los tokens que no vengan cifrados (JWS plano) y los cuyo jti fue cerrado (logout),
         * revocado o ya no tiene sesión. */
        private static async Task RejectRevokedSessionAsync(TokenValidatedContext context)
        {
            var services = context.HttpContext.RequestServices;
            var securityLog = services.GetRequiredService<ILoggerFactory>().CreateLogger("Security");
            var userId = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!JwtTokenValidation.IsEncrypted(context.SecurityToken))
            {
                securityLog.LogWarning("Token rechazado: no está cifrado (JWS plano) (usuario {UserId})", userId);
                context.Fail("TokenNotEncrypted");
                return;
            }

            var jti = (context.SecurityToken as JsonWebToken)?.Id;
            var sessionManager = services.GetRequiredService<UserSessionManager>();

            if (await sessionManager.IsRevokedAsync(jti))
            {
                securityLog.LogWarning("Token rechazado: sesión {SessionJti} revocada, cerrada o inexistente (usuario {UserId})", jti, userId);
                context.Fail("SessionRevoked");
            }
        }

        /* This method is needed to authorize SignalR javascript client.
         * SignalR can not send authorization header. So, we are getting it from query string as an encrypted text. */
        private static Task QueryStringTokenResolver(MessageReceivedContext context)
        {
            if (!context.HttpContext.Request.Path.HasValue ||
                !context.HttpContext.Request.Path.Value.StartsWith("/signalr"))
            {
                // We are just looking for signalr clients
                return Task.CompletedTask;
            }

            var qsAuthToken = context.HttpContext.Request.Query["enc_auth_token"].FirstOrDefault();
            if (qsAuthToken == null)
            {
                // Cookie value does not matches to querystring value
                return Task.CompletedTask;
            }

            try
            {
                context.Token = SimpleStringCipher.Instance.Decrypt(qsAuthToken);
            }
            catch (Exception)
            {
                // Valor manipulado o cifrado con otra frase: 401 en lugar de 500.
                context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Security")
                    .LogWarning("enc_auth_token de SignalR inválido");
                context.Fail("InvalidEncryptedToken");
            }

            return Task.CompletedTask;
        }
    }
}
