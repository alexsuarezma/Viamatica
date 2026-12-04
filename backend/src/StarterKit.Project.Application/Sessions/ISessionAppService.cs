using System.Threading.Tasks;
using Abp.Application.Services;
using StarterKit.Project.Sessions.Dto;

namespace StarterKit.Project.Sessions
{
    public interface ISessionAppService : IApplicationService
    {
        Task<GetCurrentLoginInformationsOutput> GetCurrentLoginInformations();
    }
}
