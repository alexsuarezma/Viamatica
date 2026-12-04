using System;
using System.IO;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using StarterKit.Project.App.Shared.Logging;

namespace StarterKit.Project.EntityFrameworkCore.Logging
{
    /// <summary>
    /// Configuración Serilog común a Web.Host y Migrator.
    /// Niveles y overrides salen de la sección <c>Serilog</c> de appsettings; los sinks se arman aquí
    /// porque el sub-logger de auditoría necesita un filtro por propiedad.
    /// Directorio de logs: <c>App:LogDirectory</c> (por defecto <c>App_Data/Logs</c>).
    /// </summary>
    public static class ProjectLoggingConfigurator
    {
        public const string LogDirectoryKey = "App:LogDirectory";
        public const string DefaultLogDirectory = "App_Data/Logs";

        private const string TextTemplate =
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] [{LogCategory}] [{CorrelationId}] {SourceContext} {Message:lj}{NewLine}{Exception}";

        public static LoggerConfiguration Apply(LoggerConfiguration logger, IConfiguration configuration, string application)
        {
            var directory = configuration[LogDirectoryKey];
            if (string.IsNullOrWhiteSpace(directory))
            {
                directory = DefaultLogDirectory;
            }

            // Una ruta relativa se resuelve contra el directorio de la aplicación (no contra el CWD).
            if (!Path.IsPathRooted(directory))
            {
                directory = Path.Combine(AppContext.BaseDirectory, directory);
            }

            return logger
                .MinimumLevel.Information()
                .ReadFrom.Configuration(configuration)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", application)
                .Destructure.With<SensitiveDataDestructuringPolicy>()
                .WriteTo.Console(outputTemplate: TextTemplate)
                // app-.log: todo salvo la auditoría de CUD (va a audit-.json). Seguridad queda aquí con su LogCategory.
                .WriteTo.Logger(l => l
                    .Filter.ByExcluding(e => IsCategory(e, LogCategories.Audit))
                    .WriteTo.File(
                        Path.Combine(directory, "app-.log"),
                        outputTemplate: TextTemplate,
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 30,
                        shared: true))
                // audit-.json: sólo LogCategory = Audit, formato compacto (un JSON por línea).
                .WriteTo.Logger(l => l
                    .Filter.ByIncludingOnly(e => IsCategory(e, LogCategories.Audit))
                    .WriteTo.File(
                        new CompactJsonFormatter(),
                        Path.Combine(directory, "audit-.json"),
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 30,
                        shared: true));
        }

        private static bool IsCategory(LogEvent logEvent, string category)
        {
            return logEvent.Properties.TryGetValue(LogCategories.PropertyName, out var value)
                   && value is ScalarValue scalar
                   && string.Equals(scalar.Value as string, category, StringComparison.Ordinal);
        }
    }
}
