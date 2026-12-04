using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Serilog;
using StarterKit.Project.App.Shared.Logging;
using Abp.Authorization;
using Abp.Authorization.Users;
using Abp.Configuration;
using Abp.Configuration.Startup;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.Zero.Configuration;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;
using StarterKit.Project.MultiTenancy;

namespace StarterKit.Project.Authorization
{
    public class LogInManager : AbpLogInManager<Tenant, Role, User>
    {
        public LogInManager(
            UserManager userManager, 
            IMultiTenancyConfig multiTenancyConfig,
            IRepository<Tenant> tenantRepository,
            IUnitOfWorkManager unitOfWorkManager,
            ISettingManager settingManager, 
            IRepository<UserLoginAttempt, long> userLoginAttemptRepository, 
            IUserManagementConfig userManagementConfig,
            IIocResolver iocResolver,
            IPasswordHasher<User> passwordHasher, 
            RoleManager roleManager,
            UserClaimsPrincipalFactory claimsPrincipalFactory) 
            : base(
                  userManager, 
                  multiTenancyConfig,
                  tenantRepository, 
                  unitOfWorkManager, 
                  settingManager, 
                  userLoginAttemptRepository, 
                  userManagementConfig, 
                  iocResolver, 
                  passwordHasher, 
                  roleManager, 
                  claimsPrincipalFactory)
        {
        }

        /// <summary>Sólo un usuario ACT inicia sesión (S-10): además de <c>IsActive</c>, se exige el estado.</summary>
        protected override async Task<AbpLoginResult<Tenant, User>> CreateLoginResultAsync(User user, Tenant tenant = null)
        {
            if (!user.HasStatus(App.Security.UserStatuses.UserStatusIds.Active))
            {
                return new AbpLoginResult<Tenant, User>(AbpLoginResultType.UserIsNotActive, tenant, user);
            }

            return await base.CreateLoginResultAsync(user, tenant);
        }

        /// <summary>
        /// Todo intento de login (éxito o fallo) pasa por aquí: se registra con categoría Security.
        /// Sólo se loguea el nombre de usuario si el usuario existe (nunca el texto tecleado, que puede ser un correo)
        /// y jamás la contraseña.
        /// </summary>
        public override async Task SaveLoginAttemptAsync(
            AbpLoginResult<Tenant, User> loginResult, string tenancyName, string userNameOrEmailAddress)
        {
            try
            {
                var isSuccess = loginResult.Result == AbpLoginResultType.Success;
                var userName = loginResult.User?.UserName;
                var log = Log.ForContext<LogInManager>()
                    .ForContext(LogCategories.PropertyName, LogCategories.Security)
                    .ForContext("UserName", userName ?? "(desconocido)")
                    .ForContext("TenantId", loginResult.Tenant?.Id ?? loginResult.User?.TenantId)
                    .ForContext("ClientIp", ClientInfoProvider?.ClientIpAddress)
                    .ForContext("ClientName", ClientInfoProvider?.ComputerName)
                    .ForContext("LoginResult", loginResult.Result.ToString());

                if (isSuccess)
                {
                    log.Information("Login correcto del usuario {UserName}", userName);
                }
                else if (loginResult.Result == AbpLoginResultType.LockedOut)
                {
                    log.Warning("Usuario {UserName} bloqueado por intentos fallidos de login", userName);
                }
                else
                {
                    log.Warning("Login fallido del usuario {UserName}: {LoginResult}", userName ?? "(desconocido)", loginResult.Result);
                }
            }
            catch
            {
                // El log de seguridad nunca debe impedir el flujo de login.
            }

            await base.SaveLoginAttemptAsync(loginResult, tenancyName, userNameOrEmailAddress);
        }
    }
}
