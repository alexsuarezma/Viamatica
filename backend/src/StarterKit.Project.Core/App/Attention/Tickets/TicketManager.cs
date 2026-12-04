using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Entities;
using Abp.Domain.Repositories;
using Abp.Timing;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Time;

namespace StarterKit.Project.App.Attention.Tickets
{
    /// <summary>
    /// Emisión, reasignación y anulación de turnos (Supervisor, S-30, S-31). El código sale de <see cref="ITicketCodeGenerator"/>
    /// (<c>fn_ticket_next_code</c>) en la misma transacción que el INSERT del turno (ADR-005).
    /// </summary>
    public class TicketManager : ProjectDomainServiceBase
    {
        private readonly IRepository<Ticket> _ticketRepository;
        private readonly IRepository<AttentionType, string> _attentionTypeRepository;
        private readonly FrontDeskManager _frontDeskManager;
        private readonly ITicketCodeGenerator _codeGenerator;
        private readonly IBusinessClock _businessClock;

        public TicketManager(
            IRepository<Ticket> ticketRepository,
            IRepository<AttentionType, string> attentionTypeRepository,
            FrontDeskManager frontDeskManager,
            ITicketCodeGenerator codeGenerator,
            IBusinessClock businessClock)
        {
            _ticketRepository = ticketRepository;
            _attentionTypeRepository = attentionTypeRepository;
            _frontDeskManager = frontDeskManager;
            _codeGenerator = codeGenerator;
            _businessClock = businessClock;
        }

        /// <summary>Lanza <c>DeskInactive</c>, <c>DeskHasNoAdvisors</c> o <c>TicketSequenceExhausted</c>.</summary>
        public virtual async Task<Ticket> IssueAsync(int deskId, string attentionTypeId, long supervisorUserId)
        {
            await EnsureDeskCanReceiveTicketsAsync(deskId);
            var attentionType = await _attentionTypeRepository.GetAsync(attentionTypeId);

            var today = _businessClock.Today;
            var code = await _codeGenerator.NextAsync(attentionType.Id, today);
            var ticket = Ticket.Issue(code, deskId, supervisorUserId, today, Clock.Now);
            await _ticketRepository.InsertAsync(ticket);
            return ticket;
        }

        /// <summary>Lanza <c>TicketNotPending</c>, <c>DeskInactive</c> o <c>DeskHasNoAdvisors</c>.</summary>
        public virtual async Task<Ticket> ReassignAsync(int ticketId, int newDeskId)
        {
            var ticket = await GetWithAttentionsAsync(ticketId);
            if (!ticket.IsPending)
            {
                throw new BusinessRuleException("TicketNotPending");
            }

            await EnsureDeskCanReceiveTicketsAsync(newDeskId);
            ticket.Reassign(newDeskId);
            return ticket;
        }

        /// <summary>Lanza <c>TicketNotPending</c>.</summary>
        public virtual async Task<Ticket> AnnulAsync(int ticketId, string reason)
        {
            var ticket = await GetWithAttentionsAsync(ticketId);
            ticket.Annul(reason, Clock.Now);
            return ticket;
        }

        public virtual async Task<Ticket> GetWithAttentionsAsync(int ticketId)
        {
            var ticket = await AsyncQueryableExecuter.FirstOrDefaultAsync(
                _ticketRepository.GetAllIncluding(t => t.Attentions).Where(t => t.Id == ticketId));
            return ticket ?? throw new EntityNotFoundException(typeof(Ticket), ticketId);
        }

        private async Task EnsureDeskCanReceiveTicketsAsync(int deskId)
        {
            var desk = await _frontDeskManager.GetWithAdvisorsAsync(deskId);
            if (!desk.IsActive)
            {
                throw new BusinessRuleException("DeskInactive");
            }

            if (await _frontDeskManager.CountActiveAdvisorsAsync(desk) == 0)
            {
                throw new BusinessRuleException("DeskHasNoAdvisors");
            }
        }
    }
}
