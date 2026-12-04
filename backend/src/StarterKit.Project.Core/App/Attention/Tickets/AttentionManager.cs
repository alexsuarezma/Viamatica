using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.Timing;
using StarterKit.Project.App.Attention.AttentionStatuses;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Attention.Tickets
{
    /// <summary>
    /// Operaciones del asesor sobre un turno (S-27, S-32, S-33). Cada una exige sesión de punto activa en el punto del turno y
    /// que el asesor no tenga otra atención en curso (respaldo: único parcial <c>IX_Attentions_AdvisorUserId_InProgress</c>).
    /// </summary>
    public class AttentionManager : ProjectDomainServiceBase
    {
        private readonly TicketManager _ticketManager;
        private readonly DeskSessionManager _deskSessionManager;
        private readonly IRepository<Attention> _attentionRepository;
        private readonly IRepository<Member> _memberRepository;
        private readonly IRepository<AttentionType, string> _attentionTypeRepository;

        public AttentionManager(
            TicketManager ticketManager,
            DeskSessionManager deskSessionManager,
            IRepository<Attention> attentionRepository,
            IRepository<Member> memberRepository,
            IRepository<AttentionType, string> attentionTypeRepository)
        {
            _ticketManager = ticketManager;
            _deskSessionManager = deskSessionManager;
            _attentionRepository = attentionRepository;
            _memberRepository = memberRepository;
            _attentionTypeRepository = attentionTypeRepository;
        }

        /// <summary>Toma un turno pendiente de su punto. Lanza <c>AdvisorHasAttentionInProgress</c> o <c>TicketNotPending</c>.</summary>
        public virtual async Task<Attention> StartAsync(int ticketId, long advisorUserId)
        {
            var ticket = await GetForAdvisorAsync(ticketId, advisorUserId);
            await EnsureAdvisorIsFreeAsync(advisorUserId);
            return ticket.StartAttention(advisorUserId, Clock.Now);
        }

        public virtual async Task IdentifyMemberAsync(int ticketId, int attentionId, long advisorUserId, int memberId)
        {
            var ticket = await GetForAdvisorAsync(ticketId, advisorUserId);
            var member = await _memberRepository.GetAsync(memberId);
            ticket.IdentifyMember(attentionId, advisorUserId, member.Id);
        }

        /// <summary>Lanza <c>MemberRequiredToComplete</c> o <c>AttentionNotInProgress</c>.</summary>
        public virtual async Task CompleteAsync(int ticketId, int attentionId, long advisorUserId)
        {
            var ticket = await GetForAdvisorAsync(ticketId, advisorUserId);
            ticket.CompleteAttention(attentionId, advisorUserId, Clock.Now);
        }

        /// <summary>Anula con motivo (también "no se presentó"). Lanza <c>AnnulmentReasonRequired</c> o <c>AttentionNotInProgress</c>.</summary>
        public virtual async Task AnnulAsync(int ticketId, int attentionId, long advisorUserId, string reason)
        {
            var ticket = await GetForAdvisorAsync(ticketId, advisorUserId);
            ticket.AnnulAttention(attentionId, advisorUserId, reason, Clock.Now);
        }

        /// <summary>Otro proceso de la misma visita (S-28). Lanza <c>AttentionProcessNotAllowed</c> o <c>AdvisorHasAttentionInProgress</c>.</summary>
        public virtual async Task<Attention> AddProcessAsync(int ticketId, string attentionTypeId, long advisorUserId)
        {
            var ticket = await GetForAdvisorAsync(ticketId, advisorUserId);
            var attentionType = await _attentionTypeRepository.GetAsync(attentionTypeId);
            await EnsureAdvisorIsFreeAsync(advisorUserId);
            return ticket.AddProcess(attentionType.Id, advisorUserId, Clock.Now);
        }

        private async Task<Ticket> GetForAdvisorAsync(int ticketId, long advisorUserId)
        {
            var ticket = await _ticketManager.GetWithAttentionsAsync(ticketId);
            await _deskSessionManager.EnsureActiveAsync(advisorUserId, ticket.DeskId);
            return ticket;
        }

        private async Task EnsureAdvisorIsFreeAsync(long advisorUserId)
        {
            if (await _attentionRepository.CountAsync(a =>
                    a.AdvisorUserId == advisorUserId && a.StatusId == AttentionStatusIds.InProgress) > 0)
            {
                throw new BusinessRuleException("AdvisorHasAttentionInProgress");
            }
        }
    }
}
