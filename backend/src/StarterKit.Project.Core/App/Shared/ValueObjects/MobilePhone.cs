using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Shared.ValueObjects
{
    /// <summary>Celular de Ecuador: "09" seguido de 8 dígitos ASCII.</summary>
    public sealed record MobilePhone
    {
        public const int Length = 10;
        public const string Regex = "^09[0-9]{8}$";

        public string Value { get; }

        private MobilePhone(string value)
        {
            Value = value;
        }

        /// <summary>Recorta espacios y valida. Lanza <c>InvalidMobilePhone</c>.</summary>
        public static MobilePhone Create(string value)
        {
            if (!IsValid(value))
            {
                throw new BusinessRuleException("InvalidMobilePhone");
            }

            return new MobilePhone(value.Trim());
        }

        public static bool IsValid(string value)
        {
            var trimmed = value?.Trim();
            return trimmed != null && System.Text.RegularExpressions.Regex.IsMatch(trimmed, Regex);
        }

        public override string ToString() => Value;
    }
}
