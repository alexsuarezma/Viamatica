using System;
using System.Collections.Generic;
using System.Linq;
using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Attention.Tickets
{
    /// <summary>
    /// Turno (<c>ticket</c>), raíz del agregado con sus atenciones. Al emitirse crea la atención inicial PEN (S-28).
    /// El estado no se guarda: se deriva de las atenciones (<see cref="GetStatus"/>, S-29).
    /// Las reglas que cruzan agregados (punto activo con asesores, sesión de punto, una atención ATE por asesor)
    /// las validan <c>TicketManager</c> y <c>AttentionManager</c>.
    /// </summary>
    public class Ticket : FullAuditedEntity<int>
    {
        private readonly List<Attention> _attentions = new();

        public string Code { get; private set; }

        public DateOnly BusinessDate { get; private set; }

        /// <summary>Instante de emisión (UTC).</summary>
        public DateTime IssuedTime { get; private set; }

        public string AttentionTypeId { get; private set; }

        public int DeskId { get; private set; }

        public long SupervisorUserId { get; private set; }

        public IReadOnlyCollection<Attention> Attentions => _attentions.AsReadOnly();

        protected Ticket()
        {
        }

        public static Ticket Issue(TicketCode code, int deskId, long supervisorUserId, DateOnly businessDate, DateTime now)
        {
            if (code == null)
            {
                throw new ArgumentNullException(nameof(code));
            }

            if (deskId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(deskId));
            }

            var ticket = new Ticket
            {
                Code = code.Value,
                AttentionTypeId = code.Prefix,
                DeskId = deskId,
                SupervisorUserId = DomainGuard.PositiveId(supervisorUserId, nameof(supervisorUserId)),
                BusinessDate = businessDate,
                IssuedTime = now
            };
            ticket._attentions.Add(Attention.CreatePending(ticket.Id, code.Prefix));
            return ticket;
        }

        public TicketStatus GetStatus()
        {
            if (_attentions.Count == 0)
            {
                // Un turno siempre tiene su atención inicial: si está vacía, no se cargaron (falta Include).
                throw new InvalidOperationException("Las atenciones del turno no están cargadas.");
            }

            if (_attentions.Any(a => a.IsInProgress))
            {
                return TicketStatus.InProgress;
            }

            if (_attentions.All(a => a.IsPending))
            {
                return TicketStatus.Pending;
            }

            if (_attentions.All(a => a.IsAnnulled))
            {
                return TicketStatus.Annulled;
            }

            return TicketStatus.Finished;
        }

        public bool IsPending => GetStatus() == TicketStatus.Pending;

        /// <summary>Supervisor: cambia el punto mientras el turno está pendiente. Lanza <c>TicketNotPending</c>.</summary>
        public void Reassign(int deskId)
        {
            EnsurePending();
            if (deskId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(deskId));
            }

            DeskId = deskId;
        }

        /// <summary>Supervisor: anula el turno pendiente (todas sus atenciones). Lanza <c>TicketNotPending</c>.</summary>
        public void Annul(string reason, DateTime now)
        {
            EnsurePending();
            foreach (var attention in _attentions)
            {
                attention.Annul(null, reason, now);
            }
        }

        /// <summary>Asesor: toma el turno (la atención PEN pasa a ATE). Lanza <c>TicketNotPending</c>.</summary>
        public Attention StartAttention(long advisorUserId, DateTime now)
        {
            var pending = _attentions.FirstOrDefault(a => a.IsPending);
            if (pending == null || _attentions.Any(a => a.IsInProgress))
            {
                throw new BusinessRuleException("TicketNotPending");
            }

            pending.Start(advisorUserId, now);
            return pending;
        }

        public void IdentifyMember(int attentionId, long advisorUserId, int memberId)
        {
            GetAttention(attentionId).IdentifyMember(advisorUserId, memberId);
        }

        /// <summary>Lanza <c>MemberRequiredToComplete</c> si no se identificó al socio.</summary>
        public void CompleteAttention(int attentionId, long advisorUserId, DateTime now)
        {
            GetAttention(attentionId).Complete(advisorUserId, now);
        }

        /// <summary>Asesor: anula su atención (PEN por "no se presentó" o ATE) con motivo obligatorio.</summary>
        public void AnnulAttention(int attentionId, long advisorUserId, string reason, DateTime now)
        {
            GetAttention(attentionId).Annul(advisorUserId, reason, now);
        }

        /// <summary>
        /// Asesor: agrega otro proceso a la misma visita (S-28). Hace falta que el asesor haya finalizado una atención de este turno
        /// con el socio identificado y que no tenga otra en curso. La nueva atención empieza en ATE con el mismo socio.
        /// </summary>
        public Attention AddProcess(string attentionTypeId, long advisorUserId, DateTime now)
        {
            var finished = _attentions.LastOrDefault(a => a.IsFinished && a.AdvisorUserId == advisorUserId && a.MemberId.HasValue);
            if (finished == null || _attentions.Any(a => a.IsInProgress || a.IsPending))
            {
                throw new BusinessRuleException("AttentionProcessNotAllowed");
            }

            var attention = Attention.CreateStarted(Id, attentionTypeId, finished.MemberId, advisorUserId, now);
            _attentions.Add(attention);
            return attention;
        }

        private void EnsurePending()
        {
            if (!IsPending)
            {
                throw new BusinessRuleException("TicketNotPending");
            }
        }

        private Attention GetAttention(int attentionId)
        {
            return _attentions.FirstOrDefault(a => a.Id == attentionId)
                   ?? throw new ArgumentException("La atención no pertenece al turno.", nameof(attentionId));
        }
    }

    /// <summary>Estado derivado del turno (S-29).</summary>
    public enum TicketStatus
    {
        Pending = 1,
        InProgress = 2,
        Finished = 3,
        Annulled = 4
    }
}
