namespace StarterKit.Project.App.Shared.Domain
{
    /// <summary>Montos de dinero guardados como <c>numeric(10,2)</c> (precio de plan, pagos).</summary>
    public static class MoneyRules
    {
        public const int Precision = 10;
        public const int Scale = 2;
        public const decimal MaxAmount = 99_999_999.99m;

        /// <summary>Mayor que 0, con 2 decimales como máximo y dentro de <c>numeric(10,2)</c>.</summary>
        public static bool IsValidAmount(decimal amount)
        {
            return amount > 0 && amount <= MaxAmount && decimal.Round(amount, Scale) == amount;
        }
    }
}
