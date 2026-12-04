using System;
using System.Threading.Tasks;

namespace StarterKit.Project.App.Attention.Tickets
{
    /// <summary>
    /// Puerto: siguiente código de turno para un tipo y una fecha de negocio. La implementación (<c>SqlTicketCodeGenerator</c>)
    /// llama a <c>fn_ticket_next_code</c> dentro de la transacción de la UoW (ADR-005); lanza <c>TicketSequenceExhausted</c> al pasar de 9999.
    /// </summary>
    public interface ITicketCodeGenerator
    {
        Task<TicketCode> NextAsync(string attentionTypeId, DateOnly businessDate);
    }
}
