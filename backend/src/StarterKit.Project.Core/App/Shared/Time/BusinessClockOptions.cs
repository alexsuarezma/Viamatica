using Abp.Dependency;

namespace StarterKit.Project.App.Shared.Time
{
    /// <summary>Configuración del reloj de negocio (<c>App:BusinessTimeZone</c>); la fija el host al arrancar.</summary>
    public class BusinessClockOptions : ISingletonDependency
    {
        public const string ConfigurationKey = "App:BusinessTimeZone";
        public const string DefaultTimeZoneId = "America/Guayaquil";
        public const string WindowsDefaultTimeZoneId = "SA Pacific Standard Time";

        public string TimeZoneId { get; set; } = DefaultTimeZoneId;
    }
}
