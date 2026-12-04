using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Attention.Tickets.Dto;

namespace StarterKit.Project.App.Attention.Tickets
{
    public interface ITicketAppService : IApplicationService
    {
        Task<TicketDto> Issue(IssueTicketInput input);
        Task<ListResultDto<TicketDto>> GetTodayBoard(GetTodayBoardInput input);
        Task<PagedResultDto<TicketDto>> GetAll(GetTicketsInput input);
        Task<TicketDetailDto> Get(EntityDto<int> input);
        Task<TicketDto> Reassign(ReassignTicketInput input);
        Task<TicketDto> Annul(AnnulTicketInput input);
    }
}
