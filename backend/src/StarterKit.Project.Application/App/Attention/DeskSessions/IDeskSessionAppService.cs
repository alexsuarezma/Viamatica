using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Attention.DeskSessions.Dto;

namespace StarterKit.Project.App.Attention.DeskSessions
{
    public interface IDeskSessionAppService : IApplicationService
    {
        Task<DeskSessionDto> GetMyCurrent();
        Task<DeskSessionDto> Open();
        Task<DeskSessionDto> Heartbeat();
        Task Close();
        Task<ListResultDto<DeskSessionDto>> GetActive();
        Task ForceClose(EntityDto<int> input);
    }

}
