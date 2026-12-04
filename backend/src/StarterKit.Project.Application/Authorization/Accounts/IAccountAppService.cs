using System.Threading.Tasks;
using Abp.Application.Services;
using StarterKit.Project.Authorization.Accounts.Dto;

namespace StarterKit.Project.Authorization.Accounts
{
    public interface IAccountAppService : IApplicationService
    {
        Task<RegisterOutput> Register(RegisterInput input);
    }
}
