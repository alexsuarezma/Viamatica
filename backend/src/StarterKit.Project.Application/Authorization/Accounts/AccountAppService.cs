using System;
using System.Net;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.Net.Mail;
using Abp.Timing;
using Microsoft.Extensions.Configuration;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.Authorization.Accounts.Dto;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.Authorization.Accounts
{
    /// <summary>
    /// Recuperación de contraseña (S-18): siempre responde OK para no revelar cuentas; sólo envía a usuarios ACT; el código
    /// vale 30 min y es de un solo uso. Al restablecer se revocan las sesiones abiertas.
    /// </summary>
    public class AccountAppService : ProjectAppServiceBase, IAccountAppService
    {
        public const string PasswordRegex = UserValidationRules.PasswordRegex;
        private const string DefaultClientRootAddress = "http://localhost:4200/";

        private readonly IRepository<User, long> _userRepository;
        private readonly IEmailSender _emailSender;
        private readonly UserSessionManager _userSessionManager;

        /// <summary>Opcional (Castle): fuera del host web se usa la URL por defecto.</summary>
        public IConfiguration AppConfiguration { get; set; }

        public AccountAppService(IRepository<User, long> userRepository, IEmailSender emailSender, UserSessionManager userSessionManager)
        {
            _userRepository = userRepository;
            _emailSender = emailSender;
            _userSessionManager = userSessionManager;
        }

        public async Task SendPasswordResetCode(SendPasswordResetCodeInput input)
        {
            var normalized = UserManager.NormalizeEmail(input.EmailAddress.Trim());
            var user = await _userRepository.FirstOrDefaultAsync(u => u.NormalizedEmailAddress == normalized);
            if (user == null || !user.HasStatus(UserStatusIds.Active))
            {
                Logger.Info("Solicitud de restablecimiento sin usuario activo asociado");
                return;
            }

            user.StartPasswordReset(Clock.Now);
            await CurrentUnitOfWork.SaveChangesAsync();

            var root = (AppConfiguration?["App:ClientRootAddress"] ?? DefaultClientRootAddress).TrimEnd('/');
            var link = $"{root}/account/reset-password?userId={user.Id}&resetCode={WebUtility.UrlEncode(user.PasswordResetCode)}";
            await _emailSender.SendAsync(
                user.EmailAddress,
                L("PasswordResetEmailSubject"),
                L("PasswordResetEmailBody", user.Name, link, (int)User.PasswordResetCodeLifetime.TotalMinutes),
                isBodyHtml: false);
            Logger.Info($"Código de restablecimiento enviado al usuario {user.Id}");
        }

        public async Task<ResetPasswordOutput> ResetPassword(ResetPasswordInput input)
        {
            var user = await _userRepository.FirstOrDefaultAsync(input.UserId);
            if (user == null || !user.HasStatus(UserStatusIds.Active) || !user.IsPasswordResetCodeValid(input.ResetCode, Clock.Now))
            {
                throw new BusinessRuleException("InvalidPasswordResetCode");
            }

            if (!UserValidationRules.IsValidPassword(input.Password))
            {
                throw new BusinessRuleException("PasswordRulesMessage");
            }

            await UserManager.InitializeOptionsAsync(AbpSession.TenantId);
            CheckErrors(await UserManager.ChangePasswordAsync(user, input.Password));
            user.CompletePasswordReset();
            user.AccessFailedCount = 0;
            user.LockoutEndDateUtc = null;
            await _userSessionManager.RevokeAllAsync(user.Id, null);

            return new ResetPasswordOutput { CanLogin = true, UserName = user.UserName };
        }
    }
}
