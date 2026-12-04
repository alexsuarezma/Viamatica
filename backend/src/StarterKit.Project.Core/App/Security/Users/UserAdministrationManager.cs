using System.Linq;
using System.Threading.Tasks;
using Abp.Authorization.Users;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.IdentityFramework;
using Abp.Timing;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Security.Users
{
    /// <summary>Datos de alta de un usuario (Supervisor o Asesor, S-07).</summary>
    public sealed record NewUserData(
        string UserName,
        string Name,
        string Surname,
        string EmailAddress,
        Identification Identification,
        string Password,
        string RoleName);

    /// <summary>Datos editables de un usuario.</summary>
    public sealed record UserProfileData(
        string UserName,
        string Name,
        string Surname,
        string EmailAddress,
        Identification Identification);

    /// <summary>
    /// Reglas de administración de usuarios (tabla <c>user</c>): estado inicial según el creador (S-09), reglas de nombre y
    /// contraseña, duplicados incluidos los eliminados (S-13), un rol asignable (S-07), aprobación, transiciones de estado
    /// (S-10, S-11), efectos al deshabilitar o eliminar (S-12) y protección del último administrador y del propio usuario (S-56).
    /// </summary>
    public class UserAdministrationManager : ProjectDomainServiceBase
    {
        private readonly UserManager _userManager;
        private readonly IRepository<User, long> _userRepository;
        private readonly IRepository<Role> _roleRepository;
        private readonly IRepository<UserRole, long> _userRoleRepository;
        private readonly UserSessionManager _userSessionManager;
        private readonly DeskSessionManager _deskSessionManager;
        private readonly FrontDeskManager _frontDeskManager;

        public UserAdministrationManager(
            UserManager userManager,
            IRepository<User, long> userRepository,
            IRepository<Role> roleRepository,
            IRepository<UserRole, long> userRoleRepository,
            UserSessionManager userSessionManager,
            DeskSessionManager deskSessionManager,
            FrontDeskManager frontDeskManager)
        {
            _userManager = userManager;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _userRoleRepository = userRoleRepository;
            _userSessionManager = userSessionManager;
            _deskSessionManager = deskSessionManager;
            _frontDeskManager = frontDeskManager;
        }

        /// <summary>
        /// Alta. Si el creador no puede aprobar (<c>Pages.Security.Users.Approve</c>, lo decide el AppService) queda PEN.
        /// Lanza <c>UserNameRulesMessage</c>, <c>PasswordRulesMessage</c>, <c>RoleNotAssignable</c> o un duplicado.
        /// </summary>
        public virtual async Task<User> CreateAsync(NewUserData data, bool creatorCanApprove)
        {
            EnsureValidUserName(data.UserName);
            if (!UserValidationRules.IsValidPassword(data.Password))
            {
                throw new BusinessRuleException("PasswordRulesMessage");
            }

            EnsureAssignableRole(data.RoleName);
            await EnsureUniqueAsync(data.UserName, data.EmailAddress, data.Identification, exceptUserId: null);

            var tenantId = CurrentUnitOfWork.GetTenantId();
            var user = new User
            {
                TenantId = tenantId,
                UserName = data.UserName.Trim(),
                Name = data.Name?.Trim(),
                Surname = data.Surname?.Trim(),
                EmailAddress = data.EmailAddress.Trim(),
                IsEmailConfirmed = true,
                IsLockoutEnabled = true
            };
            user.SetIdentification(data.Identification);
            user.SetNormalizedNames();
            if (!creatorCanApprove)
            {
                user.MarkPendingApproval();
            }

            await _userManager.InitializeOptionsAsync(tenantId);
            (await _userManager.CreateAsync(user, data.Password)).CheckErrors(LocalizationManager);
            await CurrentUnitOfWork.SaveChangesAsync();
            (await _userManager.SetRolesAsync(user, new[] { data.RoleName })).CheckErrors(LocalizationManager);
            return user;
        }

        public virtual async Task<User> UpdateProfileAsync(long userId, UserProfileData data)
        {
            var user = await _userRepository.GetAsync(userId);
            if (!string.Equals(user.UserName, data.UserName?.Trim(), System.StringComparison.Ordinal))
            {
                // El seed identifica al administrador inicial por su nombre: renombrarlo crearía otro en el siguiente arranque.
                if (user.UserName == StaticUserNames.Admin)
                {
                    throw new BusinessRuleException("CannotModifyProtectedUser");
                }

                EnsureValidUserName(data.UserName);
            }

            await EnsureUniqueAsync(data.UserName, data.EmailAddress, data.Identification, userId);

            user.UserName = data.UserName.Trim();
            user.Name = data.Name?.Trim();
            user.Surname = data.Surname?.Trim();
            user.EmailAddress = data.EmailAddress.Trim();
            user.SetIdentification(data.Identification);
            user.SetNormalizedNames();
            (await _userManager.UpdateAsync(user)).CheckErrors(LocalizationManager);
            return user;
        }

        /// <summary>Lanza <c>RoleNotAssignable</c>, <c>CannotModifyProtectedUser</c> o <c>LastAdministratorCannotBeRemoved</c>.</summary>
        public virtual async Task SetRoleAsync(long userId, string roleName, long actingUserId)
        {
            EnsureAssignableRole(roleName);
            var user = await GetOtherUserAsync(userId, actingUserId);
            await EnsureNotLastAdministratorAsync(user);

            // Deja de ser Asesor: libera su punto y su sesión de punto (sólo los asesores ocupan cupo, S-23/S-24).
            if (roleName != StaticRoleNames.Tenants.Advisor && await _userManager.IsInRoleAsync(user, StaticRoleNames.Tenants.Advisor))
            {
                await _deskSessionManager.CloseForUserAsync(user.Id, DeskSessionEndReasons.Forced);
                await _frontDeskManager.UnassignUserFromAnyDeskAsync(user.Id);
            }

            (await _userManager.SetRolesAsync(user, new[] { roleName })).CheckErrors(LocalizationManager);
        }

        public virtual async Task<User> ApproveAsync(long userId, long approverUserId)
        {
            var user = await _userRepository.GetAsync(userId);
            user.Approve(approverUserId, Clock.Now);
            return user;
        }

        public virtual async Task<User> RejectAsync(long userId, long approverUserId, string reason)
        {
            var user = await _userRepository.GetAsync(userId);
            user.Reject(approverUserId, reason, Clock.Now);
            await DisconnectAsync(user, actingUserId: approverUserId);
            return user;
        }

        /// <summary>
        /// ACT ↔ INA, ACT → BLO, BLO → ACT. Al deshabilitar revoca sus sesiones y cierra su sesión de punto (S-12); al reactivar
        /// valida el cupo de su punto (S-23). Lanza <c>InvalidUserStatusTransition</c>, <c>CannotModifyProtectedUser</c>,
        /// <c>LastAdministratorCannotBeRemoved</c> o <c>DeskMaxAdvisorsReached</c>.
        /// </summary>
        public virtual async Task<User> ChangeStatusAsync(long userId, string newStatusId, long actingUserId)
        {
            var user = await GetOtherUserAsync(userId, actingUserId);
            if (!User.CanChangeStatus(user.StatusId, newStatusId))
            {
                throw new BusinessRuleException("InvalidUserStatusTransition");
            }

            if (newStatusId == UserStatusIds.Active)
            {
                await _frontDeskManager.EnsureCanReactivateAdvisorAsync(user.Id);
            }
            else
            {
                await EnsureNotLastAdministratorAsync(user);
            }

            user.ChangeStatus(newStatusId);
            if (!user.IsActive)
            {
                await DisconnectAsync(user, actingUserId);
            }

            return user;
        }

        /// <summary>Limpia el bloqueo temporal por intentos fallidos y, si el estado es BLO, lo pasa a ACT (S-11).</summary>
        public virtual async Task<User> UnlockAsync(long userId, long actingUserId)
        {
            var user = await GetOtherUserAsync(userId, actingUserId);
            user.LockoutEndDateUtc = null;
            user.AccessFailedCount = 0;
            if (user.HasStatus(UserStatusIds.Blocked))
            {
                await _frontDeskManager.EnsureCanReactivateAdvisorAsync(user.Id);
                user.ChangeStatus(UserStatusIds.Active);
            }

            return user;
        }

        /// <summary>
        /// Borrado lógico: revoca sesiones, cierra la sesión de punto y lo quita de su punto (S-12).
        /// Lanza <c>CannotModifyProtectedUser</c> o <c>LastAdministratorCannotBeRemoved</c>.
        /// </summary>
        public virtual async Task DeleteAsync(long userId, long actingUserId)
        {
            var user = await GetOtherUserAsync(userId, actingUserId);
            await EnsureNotLastAdministratorAsync(user);
            await DisconnectAsync(user, actingUserId);
            await _frontDeskManager.UnassignUserFromAnyDeskAsync(user.Id);
            (await _userManager.DeleteAsync(user)).CheckErrors(LocalizationManager);
        }

        /// <summary>
        /// Nombre de usuario, correo e identificación únicos también entre eliminados (S-13). El correo y la identificación están
        /// cifrados con AES determinístico, así que la igualdad funciona en la BD.
        /// </summary>
        public virtual async Task EnsureUniqueAsync(string userName, string emailAddress, Identification identification, long? exceptUserId)
        {
            var normalizedUserName = _userManager.NormalizeName(userName?.Trim());
            var normalizedEmail = _userManager.NormalizeEmail(emailAddress?.Trim());
            var identificationValue = identification?.Value;

            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.SoftDelete))
            {
                if (await _userRepository.CountAsync(u => u.NormalizedUserName == normalizedUserName && u.Id != exceptUserId) > 0)
                {
                    throw new BusinessRuleException("UserNameAlreadyExists");
                }

                if (await _userRepository.CountAsync(u => u.NormalizedEmailAddress == normalizedEmail && u.Id != exceptUserId) > 0)
                {
                    throw new BusinessRuleException("EmailAlreadyExists");
                }

                if (identificationValue != null &&
                    await _userRepository.CountAsync(u => u.Identification == identificationValue && u.Id != exceptUserId) > 0)
                {
                    throw new BusinessRuleException("IdentificationAlreadyExists");
                }
            }
        }

        /// <summary>Lanza <c>LastAdministratorCannotBeRemoved</c> si <paramref name="user"/> es el único Admin ACT (S-56).</summary>
        public virtual async Task EnsureNotLastAdministratorAsync(User user)
        {
            if (!user.HasStatus(UserStatusIds.Active))
            {
                return;
            }

            var adminRole = await _roleRepository.FirstOrDefaultAsync(r => r.Name == StaticRoleNames.Tenants.Admin);
            if (adminRole == null)
            {
                return;
            }

            var adminUserIds = (await _userRoleRepository.GetAllListAsync(ur => ur.RoleId == adminRole.Id))
                .Select(ur => ur.UserId)
                .ToList();
            if (!adminUserIds.Contains(user.Id))
            {
                return;
            }

            var otherActiveAdmins = await _userRepository.CountAsync(u =>
                adminUserIds.Contains(u.Id) && u.Id != user.Id && u.StatusId == UserStatusIds.Active);
            if (otherActiveAdmins == 0)
            {
                throw new BusinessRuleException("LastAdministratorCannotBeRemoved");
            }
        }

        private async Task<User> GetOtherUserAsync(long userId, long actingUserId)
        {
            if (userId == actingUserId)
            {
                // Nadie cambia su propio estado o rol ni se elimina a sí mismo (S-56).
                throw new BusinessRuleException("CannotModifyProtectedUser");
            }

            return await _userRepository.GetAsync(userId);
        }

        /// <summary>
        /// Revoca sus sesiones (en su propia UoW, ver <see cref="UserSessionManager"/>) y cierra su sesión de punto. Si la
        /// operación externa falla después, las sesiones quedan revocadas: el usuario sólo tendrá que volver a iniciar sesión.
        /// </summary>
        private async Task DisconnectAsync(User user, long actingUserId)
        {
            await _userSessionManager.RevokeAllAsync(user.Id, actingUserId);
            await _deskSessionManager.CloseForUserAsync(user.Id, DeskSessionEndReasons.Forced);
        }

        private static void EnsureValidUserName(string userName)
        {
            if (!UserValidationRules.IsValidUserName(userName?.Trim()))
            {
                throw new BusinessRuleException("UserNameRulesMessage");
            }
        }

        private static void EnsureAssignableRole(string roleName)
        {
            if (!StaticRoleNames.Tenants.Assignable.Contains(roleName))
            {
                throw new BusinessRuleException("RoleNotAssignable");
            }
        }
    }
}
