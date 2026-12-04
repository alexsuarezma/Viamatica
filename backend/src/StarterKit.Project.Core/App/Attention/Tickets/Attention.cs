using System;
using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Attention.AttentionStatuses;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Attention.Tickets
{
    /// <summary>
    /// Proceso de una visita (<c>attention</c>). Hijo de <see cref="Ticket"/>: todos los cambios pasan por la raíz.
    /// Estados: PEN → ATE → FIN; PEN/ATE → ANU.
    /// </summary>
    public class Attention : FullAuditedEntity<int>
    {
        public const int MaxAnnulmentReasonLength = 250;

        public int TicketId { get; private set; }

        /// <summary>Socio atendido; null hasta identificarlo. Hace falta para finalizar (S-33).</summary>
        public int? MemberId { get; private set; }

        public string AttentionTypeId { get; private set; }

        public int StatusId { get; private set; }

        public long? AdvisorUserId { get; private set; }

        public DateTime? StartTime { get; private set; }

        public DateTime? EndTime { get; private set; }

        public string AnnulmentReason { get; private set; }

        public bool IsPending => StatusId == AttentionStatusIds.Pending;

        public bool IsInProgress => StatusId == AttentionStatusIds.InProgress;

        public bool IsFinished => StatusId == AttentionStatusIds.Finished;

        public bool IsAnnulled => StatusId == AttentionStatusIds.Annulled;

        protected Attention()
        {
        }

        internal static Attention CreatePending(int ticketId, string attentionTypeId)
        {
            return new Attention
            {
                TicketId = ticketId,
                AttentionTypeId = DomainGuard.CatalogCode(attentionTypeId, nameof(attentionTypeId)),
                StatusId = AttentionStatusIds.Pending
            };
        }

        internal static Attention CreateStarted(int ticketId, string attentionTypeId, int? memberId, long advisorUserId, DateTime now)
        {
            var attention = CreatePending(ticketId, attentionTypeId);
            attention.MemberId = memberId;
            attention.Start(advisorUserId, now);
            return attention;
        }

        internal void Start(long advisorUserId, DateTime now)
        {
            if (!IsPending)
            {
                throw new BusinessRuleException("TicketNotPending");
            }

            AdvisorUserId = DomainGuard.PositiveId(advisorUserId, nameof(advisorUserId));
            StartTime = now;
            StatusId = AttentionStatusIds.InProgress;
        }

        internal void IdentifyMember(long advisorUserId, int memberId)
        {
            EnsureInProgressBy(advisorUserId);
            if (memberId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(memberId));
            }

            MemberId = memberId;
        }

        internal void Complete(long advisorUserId, DateTime now)
        {
            EnsureInProgressBy(advisorUserId);
            if (!MemberId.HasValue)
            {
                throw new BusinessRuleException("MemberRequiredToComplete");
            }

            EndTime = now;
            StatusId = AttentionStatusIds.Finished;
        }

        /// <summary>Anula una atención PEN o ATE. <paramref name="advisorUserId"/> null = la anula el Supervisor con el turno.</summary>
        internal void Annul(long? advisorUserId, string reason, DateTime now)
        {
            if (IsFinished || IsAnnulled)
            {
                throw new BusinessRuleException("AttentionNotInProgress");
            }

            if (IsInProgress)
            {
                if (!advisorUserId.HasValue)
                {
                    throw new BusinessRuleException("TicketNotPending");
                }

                EnsureInProgressBy(advisorUserId.Value);
            }

            if (advisorUserId.HasValue && string.IsNullOrWhiteSpace(reason))
            {
                throw new BusinessRuleException("AnnulmentReasonRequired");
            }

            AnnulmentReason = DomainGuard.OptionalText(reason, nameof(reason), MaxAnnulmentReasonLength);
            AdvisorUserId ??= advisorUserId;
            EndTime = now;
            StatusId = AttentionStatusIds.Annulled;
        }

        private void EnsureInProgressBy(long advisorUserId)
        {
            if (!IsInProgress || AdvisorUserId != advisorUserId)
            {
                throw new BusinessRuleException("AttentionNotInProgress");
            }
        }
    }
}
