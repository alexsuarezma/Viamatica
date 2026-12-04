using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using StarterKit.Project.App.Attention.Tickets;

namespace StarterKit.Project.Tests.Fakes
{
    /// <summary>
    /// Sustituye a <c>SqlTicketCodeGenerator</c> en las pruebas con InMemory (sin funciones SQL): un contador en memoria
    /// por (tipo, fecha). <see cref="TicketCode.From"/> lanza <c>TicketSequenceExhausted</c> al pasar de 9999.
    /// </summary>
    public class FakeTicketCodeGenerator : ITicketCodeGenerator
    {
        private readonly ConcurrentDictionary<(string AttentionTypeId, DateOnly BusinessDate), int> _sequences = new();

        public Task<TicketCode> NextAsync(string attentionTypeId, DateOnly businessDate)
        {
            var number = _sequences.AddOrUpdate((attentionTypeId, businessDate), 1, (_, last) => last + 1);
            return Task.FromResult(TicketCode.From(attentionTypeId, number));
        }

        /// <summary>Fija el último número emitido (p. ej. 9999 para probar el agotamiento).</summary>
        public void SetLastNumber(string attentionTypeId, DateOnly businessDate, int lastNumber) =>
            _sequences[(attentionTypeId, businessDate)] = lastNumber;
    }
}
