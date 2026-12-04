using System.Threading.Tasks;
using Abp.Application.Services;
using StarterKit.Project.Authorization.Accounts.Dto;

namespace StarterKit.Project.Authorization.Accounts
{
    /// <summary>Recuperación de contraseña (S-18). Sin auto-registro: los usuarios los crean Admin y Supervisor.</summary>
    public interface IAccountAppService : IApplicationService
    {
        Task SendPasswordResetCode(SendPasswordResetCodeInput input);
        Task<ResetPasswordOutput> ResetPassword(ResetPasswordInput input);
    }
}
