using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Abp.AspNetCore.Mvc.Authorization;
using Abp.Timing;
using StarterKit.Project.App.Security.UserSessions;
using Abp.Authorization;
using Abp.Authorization.Users;
using Abp.MultiTenancy;
using Abp.Runtime.Security;
using StarterKit.Project.Authentication.JwtBearer;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Users;
using StarterKit.Project.Models.TokenAuth;
using StarterKit.Project.MultiTenancy;

namespace StarterKit.Project.Controllers
{
    [Route("api/[controller]/[action]")]
    public class TokenAuthController : ProjectControllerBase
    {
        private readonly LogInManager _logInManager;
        private readonly ITenantCache _tenantCache;
        private readonly AbpLoginResultTypeHelper _abpLoginResultTypeHelper;
        private readonly TokenAuthConfiguration _configuration;
        private readonly AccessTokenFactory _accessTokenFactory;
        private readonly UserSessionManager _userSessionManager;
        private readonly ILogger _securityLog;

        private readonly StarterKit.Project.App.Attention.DeskSessions.DeskSessionManager _deskSessionManager;

        public TokenAuthController(
            LogInManager logInManager,
            ITenantCache tenantCache,
            AbpLoginResultTypeHelper abpLoginResultTypeHelper,
            TokenAuthConfiguration configuration,
            AccessTokenFactory accessTokenFactory,
            UserSessionManager userSessionManager,
            StarterKit.Project.App.Attention.DeskSessions.DeskSessionManager deskSessionManager,
            ILoggerFactory loggerFactory)
        {
            _deskSessionManager = deskSessionManager;
            _logInManager = logInManager;
            _tenantCache = tenantCache;
            _abpLoginResultTypeHelper = abpLoginResultTypeHelper;
            _configuration = configuration;
            _accessTokenFactory = accessTokenFactory;
            _userSessionManager = userSessionManager;
            _securityLog = loggerFactory.CreateLogger("Security");
        }

        [HttpPost]
        public async Task<AuthenticateResultModel> Authenticate([FromBody] AuthenticateModel model)
        {
            var loginResult = await GetLoginResultAsync(
                model.UserNameOrEmailAddress,
                model.Password,
                GetTenancyNameOrNull()
            );

            var (accessToken, jti, expires) = _accessTokenFactory.Create(loginResult.Identity);

            await _userSessionManager.StartAsync(
                loginResult.User.Id,
                loginResult.User.TenantId,
                jti,
                Clock.Normalize(expires),
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                Request.Headers["User-Agent"].ToString());

            _securityLog.LogInformation("Sesión {SessionJti} iniciada para el usuario {UserId}", jti, loginResult.User.Id);

            return new AuthenticateResultModel
            {
                AccessToken = accessToken,
                EncryptedAccessToken = GetEncryptedAccessToken(accessToken),
                ExpireInSeconds = (int)_configuration.Expiration.TotalSeconds,
                UserId = loginResult.User.Id
            };
        }

        /// <summary>Cierra la sesión del token actual (logout y revocación del jti) y la sesión de punto del usuario (S-26).</summary>
        [HttpPost]
        [AbpMvcAuthorize]
        public async Task Logout()
        {
            var jti = User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
            var closed = !string.IsNullOrEmpty(jti) && await _userSessionManager.EndAsync(jti);
            if (AbpSession.UserId.HasValue)
            {
                await _deskSessionManager.CloseForUserAsync(AbpSession.UserId.Value,
                    StarterKit.Project.App.Attention.DeskSessions.DeskSessionEndReasons.Logout);
            }

            _securityLog.LogInformation(
                "Logout del usuario {UserId} (sesión {SessionJti}, cerrada: {Closed})", AbpSession.UserId, jti, closed);
        }

        private string GetTenancyNameOrNull()
        {
            if (!AbpSession.TenantId.HasValue)
            {
                return null;
            }

            return _tenantCache.GetOrNull(AbpSession.TenantId.Value)?.TenancyName;
        }

        private async Task<AbpLoginResult<Tenant, User>> GetLoginResultAsync(string usernameOrEmailAddress, string password, string tenancyName)
        {
            var loginResult = await _logInManager.LoginAsync(usernameOrEmailAddress, password, tenancyName);

            switch (loginResult.Result)
            {
                case AbpLoginResultType.Success:
                    return loginResult;
                default:
                    throw _abpLoginResultTypeHelper.CreateExceptionForFailedLoginAttempt(loginResult.Result, usernameOrEmailAddress, tenancyName);
            }
        }

        private string GetEncryptedAccessToken(string accessToken)
        {
            return SimpleStringCipher.Instance.Encrypt(accessToken);
        }
    }
}
