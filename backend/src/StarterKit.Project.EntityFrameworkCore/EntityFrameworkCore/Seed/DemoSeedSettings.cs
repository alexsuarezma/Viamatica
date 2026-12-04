namespace StarterKit.Project.EntityFrameworkCore.Seed
{
    /// <summary>
    /// Configuración de los datos demo, leída por el proceso anfitrión (Migrator o Web.Host) de SU configuración:
    /// <c>App:SeedDemoData</c> (variable <c>App__SeedDemoData</c>) y <c>App:DemoUserPassword</c> (<c>App__DemoUserPassword</c>).
    /// La contraseña nunca se registra ni se muestra.
    /// </summary>
    public class DemoSeedSettings
    {
        public const string SeedDemoDataKey = "App:SeedDemoData";
        public const string DemoUserPasswordKey = "App:DemoUserPassword";

        public static readonly DemoSeedSettings Disabled = new(false, null);

        public DemoSeedSettings(bool seedDemoData, string demoUserPassword)
        {
            SeedDemoData = seedDemoData;
            DemoUserPassword = demoUserPassword;
        }

        public bool SeedDemoData { get; }

        public string DemoUserPassword { get; }

        /// <summary>Interpreta el valor crudo de <c>App:SeedDemoData</c>: sólo "true" (sin distinguir mayúsculas) activa la demo.</summary>
        public static DemoSeedSettings FromConfiguration(string seedDemoData, string demoUserPassword)
        {
            return new DemoSeedSettings(bool.TryParse(seedDemoData?.Trim(), out var enabled) && enabled, demoUserPassword);
        }
    }
}
