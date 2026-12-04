using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Abp.Runtime.Session;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Attention.Tickets.Dto;
using StarterKit.Project.App.Shared.Time;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Attention.Tickets
{
    /// <summary>Turnos (tabla <c>ticket</c>), sólo Supervisor. "D" del CRUD = anular (S-48).</summary>
    [AbpAuthorize(PermissionNames.Pages_Attention_Tickets)]
    public class TicketAppService : ProjectAppServiceBase, ITicketAppService
    {
        private readonly IRepository<Ticket> _ticketRepository;
        private readonly TicketManager _ticketManager;
        private readonly TicketReadModel _readModel;
        private readonly IBusinessClock _businessClock;

        public TicketAppService(
            IRepository<Ticket> ticketRepository,
            TicketManager ticketManager,
            TicketReadModel readModel,
            IBusinessClock businessClock)
        {
            _ticketRepository = ticketRepository;
            _ticketManager = ticketManager;
            _readModel = readModel;
            _businessClock = businessClock;
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_Tickets_Create)]
        public async Task<TicketDto> Issue(IssueTicketInput input)
        {
            var ticket = await _ticketManager.IssueAsync(input.DeskId, input.AttentionTypeId, AbpSession.GetUserId());
            await CurrentUnitOfWork.SaveChangesAsync();
            return await GetDtoAsync(ticket.Id);
        }

        public async Task<ListResultDto<TicketDto>> GetTodayBoard(GetTodayBoardInput input)
        {
            var today = _businessClock.Today;
            var userId = AbpSession.GetUserId();
            var tickets = await _ticketRepository.GetAllIncluding(t => t.Attentions)
                .Where(t => t.BusinessDate == today)
                .WhereIf(input.DeskId.HasValue, t => t.DeskId == input.DeskId)
                .WhereIf(input.OnlyMine, t => t.SupervisorUserId == userId)
                .OrderBy(t => t.IssuedTime)
                .ToListAsync();

            var items = (await _readModel.ToDtosAsync(tickets))
                .Where(t => string.IsNullOrEmpty(input.Status) || t.Status == input.Status)
                .Cast<TicketDto>()
                .ToList();
            return new ListResultDto<TicketDto>(items);
        }

        public async Task<PagedResultDto<TicketDto>> GetAll(GetTicketsInput input)
        {
            var today = _businessClock.Today;
            var from = input.From ?? today;
            var to = input.To ?? from;
            var query = _ticketRepository.GetAllIncluding(t => t.Attentions)
                .Where(t => t.BusinessDate >= from && t.BusinessDate <= to)
                .WhereIf(input.DeskId.HasValue, t => t.DeskId == input.DeskId)
                .WhereIf(!string.IsNullOrWhiteSpace(input.AttentionTypeId), t => t.AttentionTypeId == input.AttentionTypeId)
                .WhereIf(!string.IsNullOrWhiteSpace(input.Code), t => t.Code == input.Code.Trim().ToUpper())
                .WhereIf(input.SupervisorUserId.HasValue, t => t.SupervisorUserId == input.SupervisorUserId);

            var total = await query.CountAsync();
            var tickets = await query.OrderByDescending(t => t.IssuedTime).PageBy(input).ToListAsync();
            return new PagedResultDto<TicketDto>(total, (await _readModel.ToDtosAsync(tickets)).Cast<TicketDto>().ToList());
        }

        public Task<TicketDetailDto> Get(EntityDto<int> input) => GetDtoAsync(input.Id);

        [AbpAuthorize(PermissionNames.Pages_Attention_Tickets_Edit)]
        public async Task<TicketDto> Reassign(ReassignTicketInput input)
        {
            await _ticketManager.ReassignAsync(input.TicketId, input.DeskId);
            await CurrentUnitOfWork.SaveChangesAsync();
            return await GetDtoAsync(input.TicketId);
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_Tickets_Delete)]
        public async Task<TicketDto> Annul(AnnulTicketInput input)
        {
            await _ticketManager.AnnulAsync(input.TicketId, input.Reason);
            await CurrentUnitOfWork.SaveChangesAsync();
            return await GetDtoAsync(input.TicketId);
        }

        private async Task<TicketDetailDto> GetDtoAsync(int ticketId)
        {
            var ticket = await _ticketManager.GetWithAttentionsAsync(ticketId);
            return (await _readModel.ToDtosAsync(new[] { ticket })).Single();
        }
    }
}
