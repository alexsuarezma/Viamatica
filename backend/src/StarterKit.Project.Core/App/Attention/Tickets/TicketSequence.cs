using System;

namespace StarterKit.Project.App.Attention.Tickets
{
    /// <summary>
    /// Contador diario de turnos por tipo (PK <c>(AttentionTypeId, BusinessDate)</c>). Clase de persistencia, no agregado:
    /// sólo la escribe <c>fn_ticket_next_code</c> (ADR-005).
    /// </summary>
    public class TicketSequence
    {
        public string AttentionTypeId { get; private set; }

        public DateOnly BusinessDate { get; private set; }

        public int LastNumber { get; private set; }

        protected TicketSequence()
        {
        }
    }
}
