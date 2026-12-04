namespace StarterKit.Project.EntityFrameworkCore.Seed
{
    /// <summary>
    /// Valores que el proceso anfitrión (Migrator o Web.Host) entrega al seed, leídos de SU configuración
    /// (App:AdminPassword / variable App__AdminPassword). Nunca se registra ni se muestra el valor.
    /// </summary>
    public class AdminSeedSettings
    {
        public const string ConfigurationKey = "App:AdminPassword";

        public AdminSeedSettings(string adminPassword)
        {
            AdminPassword = adminPassword;
        }

        public string AdminPassword { get; }
    }
}
