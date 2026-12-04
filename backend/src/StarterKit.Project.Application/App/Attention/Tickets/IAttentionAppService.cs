using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Attention.Tickets.Dto;

namespace StarterKit.Project.App.Attention.Tickets
{
    public interface IAttentionAppService : IApplicationService
    {
        Task<ListResultDto<QueueItemDto>> GetMyQueue();
        Task<TicketDetailDto> GetCurrent();
        Task<PagedResultDto<AttentionDto>> GetAll(GetAttentionsInput input);
        Task<AttentionDto> Start(StartAttentionInput input);
        Task<AttentionDto> IdentifyMember(IdentifyMemberInput input);
        Task<AttentionDto> AddProcess(AddProcessInput input);
        Task<AttentionDto> Complete(EntityDto<int> input);
        Task<AttentionDto> Annul(AnnulAttentionInput input);
    }
}
