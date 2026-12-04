using System;
using System.Threading.Tasks;
using Abp.Dependency;
using Npgsql;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Shared.Data;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.EntityFrameworkCore.Queries
{
    /// <summary>
    /// <see cref="ITicketCodeGenerator"/> sobre <c>fn_ticket_next_code</c>. Corre en la transacción de la UoW
    /// (el número y el INSERT del ticket son atómicos, ADR-005).
    /// </summary>
    public class SqlTicketCodeGenerator : ITicketCodeGenerator, ITransientDependency
    {
        public const string SequenceExhaustedMessage = "TICKET_SEQUENCE_EXHAUSTED";
        private const string RaiseExceptionSqlState = "P0001";

        private readonly IStoredProcedureExecutor _executor;

        public SqlTicketCodeGenerator(IStoredProcedureExecutor executor)
        {
            _executor = executor;
        }

        public async Task<TicketCode> NextAsync(string attentionTypeId, DateOnly businessDate)
        {
            string code;
            try
            {
                code = await _executor.ScalarAsync<string>(
                    StoredProcedureNames.TicketNextCode,
                    new DbParam("p_attention_type_id", attentionTypeId),
                    new DbParam("p_business_date", businessDate));
            }
            catch (PostgresException ex) when (IsSequenceExhausted(ex))
            {
                throw new BusinessRuleException("TicketSequenceExhausted", TicketCode.MaxNumber);
            }

            return TicketCode.Parse(code);
        }

        public static bool IsSequenceExhausted(PostgresException ex) =>
            ex.SqlState == RaiseExceptionSqlState && ex.MessageText == SequenceExhaustedMessage;
    }
}
