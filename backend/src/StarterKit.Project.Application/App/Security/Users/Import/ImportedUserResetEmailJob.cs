using System;
using System.Threading.Tasks;
using Abp.BackgroundJobs;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.Timing;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.Authorization.Accounts;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Security.Users.Import
{
    /// <summary>Argumentos del correo de restablecimiento de un usuario importado: sólo ids, nada sensible queda en la cola.</summary>
    [Serializable]
    public class ImportedUserResetEmailArgs
    {
        public int? TenantId { get; set; }

        public long UserId { get; set; }
    }

    /// <summary>
    /// Envía en segundo plano el correo de restablecimiento: a un usuario importado sin contraseña (S-55) y en
    /// "Olvidé mi contraseña" (S-18), para que la carga
    /// no espere al SMTP fila por fila. Se encola dentro de la UoW de la fila: si la fila no se guarda, no hay correo.
    /// Si el código ya venció o el usuario ya no está ACT no envía nada (puede usar "Olvidé mi contraseña").
    /// </summary>
    public class ImportedUserResetEmailJob : AsyncBackgroundJob<ImportedUserResetEmailArgs>, ITransientDependency
    {
        private readonly IRepository<User, long> _userRepository;
        private readonly PasswordResetMailer _passwordResetMailer;

        public ImportedUserResetEmailJob(IRepository<User, long> userRepository, PasswordResetMailer passwordResetMailer)
        {
            _userRepository = userRepository;
            _passwordResetMailer = passwordResetMailer;
        }

        public override async Task ExecuteAsync(ImportedUserResetEmailArgs args)
        {
            using var uow = UnitOfWorkManager.Begin();
            using (UnitOfWorkManager.Current.SetTenantId(args.TenantId))
            {
                var user = await _userRepository.FirstOrDefaultAsync(args.UserId);
                if (user == null || !user.HasStatus(UserStatusIds.Active) || !user.IsPasswordResetCodeValid(user.PasswordResetCode, Clock.Now))
                {
                    await uow.CompleteAsync();
                    return;
                }

                try
                {
                    await _passwordResetMailer.SendAsync(user);
                }
                catch (Exception ex)
                {
                    // Sólo el tipo: el mensaje del SMTP puede traer la dirección. La excepción genérica hace que ABP reintente.
                    // Sólo tipos y códigos (sin mensajes): el mensaje del SMTP puede traer la dirección.
                    var status = ex is System.Net.Mail.SmtpException smtp ? smtp.StatusCode.ToString() : "-";
                    var inner = ex.InnerException is System.Net.Sockets.SocketException socket
                        ? $"SocketException({socket.SocketErrorCode})"
                        : ex.InnerException?.GetType().Name ?? "-";
                    Logger.Warn($"No se pudo enviar el correo de restablecimiento al usuario {user.Id}: {ex.GetType().Name} (estado {status}, causa {inner})");
                    throw new InvalidOperationException("Envío del correo de restablecimiento fallido; se reintentará.");
                }
            }

            await uow.CompleteAsync();
            Logger.Info($"Código de restablecimiento enviado al usuario importado {args.UserId}");
        }
    }
}
