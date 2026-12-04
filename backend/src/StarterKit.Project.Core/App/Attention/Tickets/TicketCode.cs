using System;
using System.Globalization;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Attention.Tickets
{
    /// <summary>
    /// Código de turno <c>AAA9999</c>: prefijo = tipo de atención, número diario de 1 a 9999 (S-30).
    /// </summary>
    public sealed record TicketCode
    {
        public const int Length = 7;
        public const int MaxNumber = 9999;
        public const string Regex = "^[A-Z]{3}[0-9]{4}$";

        public string Value { get; }

        public string Prefix => Value.Substring(0, CatalogConsts.CodeLength);

        public int Number => int.Parse(Value.Substring(CatalogConsts.CodeLength), CultureInfo.InvariantCulture);

        private TicketCode(string value)
        {
            Value = value;
        }

        /// <summary>Arma el código. Lanza <c>TicketSequenceExhausted</c> si el número pasa de 9999.</summary>
        public static TicketCode From(string attentionTypeId, int number)
        {
            var prefix = DomainGuard.CatalogCode(attentionTypeId, nameof(attentionTypeId));
            if (number > MaxNumber)
            {
                throw new BusinessRuleException("TicketSequenceExhausted", MaxNumber);
            }

            if (number < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(number));
            }

            return new TicketCode(prefix + number.ToString("D4", CultureInfo.InvariantCulture));
        }

        /// <summary>Valida un código ya generado (p. ej. el que devuelve <c>fn_ticket_next_code</c>).</summary>
        public static TicketCode Parse(string value)
        {
            if (value == null || value.Length != Length || !System.Text.RegularExpressions.Regex.IsMatch(value, Regex) || value.EndsWith("0000", StringComparison.Ordinal))
            {
                throw new ArgumentException("Código de turno inválido.", nameof(value));
            }

            return new TicketCode(value);
        }

        public override string ToString() => Value;
    }
}
