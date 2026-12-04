using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Shared.ValueObjects
{
    /// <summary>
    /// Número de identificación (cédula o RUC): de 10 a 13 dígitos ASCII. Se guarda cifrado (ADR-002),
    /// así que sólo admite búsquedas por igualdad.
    /// </summary>
    public sealed record Identification
    {
        public const int MinLength = 10;
        public const int MaxLength = 13;

        /// <summary><c>[0-9]</c> y no <c>\d</c>: en .NET <c>\d</c> acepta dígitos Unicode (árabes, devanagari…).</summary>
        public const string Regex = "^[0-9]{10,13}$";

        public string Value { get; }

        private Identification(string value)
        {
            Value = value;
        }

        /// <summary>Recorta espacios y valida. Lanza <c>InvalidIdentification</c>.</summary>
        public static Identification Create(string value)
        {
            if (!IsValid(value))
            {
                throw new BusinessRuleException("InvalidIdentification");
            }

            return new Identification(value.Trim());
        }

        public static bool IsValid(string value)
        {
            var trimmed = value?.Trim();
            return trimmed != null && System.Text.RegularExpressions.Regex.IsMatch(trimmed, Regex);
        }

        public override string ToString() => Value;
    }
}
