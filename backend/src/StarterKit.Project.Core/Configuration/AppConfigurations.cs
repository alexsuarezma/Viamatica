using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Abp.Extensions;
using Abp.Reflection.Extensions;

namespace StarterKit.Project.Configuration
{
    public static class AppConfigurations
    {
        private static readonly ConcurrentDictionary<string, IConfigurationRoot> _configurationCache;

        static AppConfigurations()
        {
            _configurationCache = new ConcurrentDictionary<string, IConfigurationRoot>();
        }

        public static IConfigurationRoot Get(string path, string environmentName = null)
        {
            var cacheKey = path + "#" + environmentName;
            return _configurationCache.GetOrAdd(
                cacheKey,
                _ => BuildConfiguration(path, environmentName)
            );
        }

        /// <summary>
        /// Entorno para procesos sin host web (Migrator, design-time EF): ASPNETCORE_ENVIRONMENT,
        /// DOTNET_ENVIRONMENT o, si no hay ninguno, Development (uso local).
        /// </summary>
        public static string GetEnvironmentNameOrDefault()
        {
            var name = System.Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            if (name.IsNullOrWhiteSpace())
            {
                name = System.Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
            }

            return name.IsNullOrWhiteSpace() ? "Development" : name;
        }

        private static IConfigurationRoot BuildConfiguration(string path, string environmentName = null)
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(path)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);

            if (!environmentName.IsNullOrWhiteSpace())
            {
                builder = builder.AddJsonFile($"appsettings.{environmentName}.json", optional: true);
            }

            builder = builder.AddEnvironmentVariables();

            return builder.Build();
        }
    }
}
