namespace StarterKit.Project.EntityFrameworkCore.Repositories
{
    /// <summary>Opciones del ejecutor, leídas por el host de App:CommandTimeout (segundos).</summary>
    public class StoredProcedureOptions
    {
        public const string ConfigurationKey = "App:CommandTimeout";
        public const int DefaultTimeoutSeconds = 60;

        public StoredProcedureOptions(int commandTimeoutSeconds)
        {
            CommandTimeoutSeconds = commandTimeoutSeconds > 0 ? commandTimeoutSeconds : DefaultTimeoutSeconds;
        }

        public int CommandTimeoutSeconds { get; }

        public static StoredProcedureOptions FromConfiguration(string value) =>
            new StoredProcedureOptions(int.TryParse(value, out var seconds) ? seconds : DefaultTimeoutSeconds);
    }
}
