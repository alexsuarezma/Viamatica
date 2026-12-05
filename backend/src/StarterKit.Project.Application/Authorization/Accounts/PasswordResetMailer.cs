using System.Net;
using System.Threading.Tasks;
using Abp;
using Abp.Dependency;
using Abp.Net.Mail;
using Microsoft.Extensions.Configuration;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.Authorization.Accounts
{
    /// <summary>
    /// Correo con el enlace de restablecimiento (S-18). El código ya debe estar generado con <see cref="User.StartPasswordReset"/>
    /// y guardado. Lo usan el "olvidé mi contraseña" y la carga masiva de usuarios sin contraseña (S-55).
    /// </summary>
    public class PasswordResetMailer : AbpServiceBase, ITransientDependency
    {
        private const string DefaultClientRootAddress = "http://localhost:4200/";

        private readonly IEmailSender _emailSender;

        /// <summary>Opcional (Castle): fuera del host web se usa la URL por defecto.</summary>
        public IConfiguration AppConfiguration { get; set; }

        public PasswordResetMailer(IEmailSender emailSender)
        {
            _emailSender = emailSender;
            LocalizationSourceName = ProjectConsts.LocalizationSourceName;
        }

        public virtual async Task SendAsync(User user)
        {
            var root = (AppConfiguration?["App:ClientRootAddress"] ?? DefaultClientRootAddress).TrimEnd('/');
            var link = $"{root}/account/reset-password?userId={user.Id}&resetCode={WebUtility.UrlEncode(user.PasswordResetCode)}";
            await _emailSender.SendAsync(
                user.EmailAddress,
                L("PasswordResetEmailSubject"),
                L("PasswordResetEmailBody", user.Name, link, (int)User.PasswordResetCodeLifetime.TotalMinutes),
                isBodyHtml: false);
        }
    }
}
