using System;
using Castle.Facilities.Logging;
using Abp;
using Castle.Services.Logging.SerilogIntegration;
using Microsoft.Extensions.Configuration;
using SerilogLog = Serilog.Log;
using Serilog;
using StarterKit.Project.EntityFrameworkCore.Logging;
using Abp.Collections.Extensions;
using Abp.Dependency;

namespace StarterKit.Project.Migrator
{
    public class Program
    {
        private static bool _quietMode;

        public static void Main(string[] args)
        {
            ParseArgs(args);

            // Misma configuración que el Migrator ya usa (appsettings + variables de entorno) para niveles y sinks.
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddEnvironmentVariables()
                .Build();
            SerilogLog.Logger = ProjectLoggingConfigurator.Apply(new LoggerConfiguration(), configuration, "Project.Migrator")
                .CreateLogger();

            var exitCode = 1;
            try
            {
                exitCode = Run();
            }
            catch (Exception ex)
            {
                SerilogLog.Fatal(ex, "La migración terminó con error");
                exitCode = 1;
            }
            finally
            {
                SerilogLog.CloseAndFlush();
            }

            // Environment.Exit no ejecuta los finally: se llama después de vaciar los logs.
            if (_quietMode || exitCode != 0)
            {
                Environment.Exit(exitCode);
            }
        }

        /// <summary>Ejecuta las migraciones; devuelve 0 si todo salió bien, 1 si no (sólo se usa en modo -q).</summary>
        private static int Run()
        {
            using (var bootstrapper = AbpBootstrapper.Create<ProjectMigratorModule>())
            {
                bootstrapper.IocManager.IocContainer
                    .AddFacility<LoggingFacility>(
                        f => f.LogUsing(new SerilogFactory(SerilogLog.Logger))
                    );

                bootstrapper.Initialize();

                using (var migrateExecuter = bootstrapper.IocManager.ResolveAsDisposable<MultiTenantMigrateExecuter>())
                {
                    var migrationSucceeded = migrateExecuter.Object.Run(_quietMode);

                    if (!_quietMode)
                    {
                        Console.WriteLine("Press ENTER to exit...");
                        Console.ReadLine();
                    }

                    return Convert.ToInt32(!migrationSucceeded);
                }
            }
        }

        private static void ParseArgs(string[] args)
        {
            if (args.IsNullOrEmpty())
            {
                return;
            }

            foreach (var arg in args)
            {
                switch (arg)
                {
                    case "-q":
                        _quietMode = true;
                        break;
                }
            }
        }
    }
}
