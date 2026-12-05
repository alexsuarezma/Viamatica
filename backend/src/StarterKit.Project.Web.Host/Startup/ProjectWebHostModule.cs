using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Abp.Modules;
using Abp.Reflection.Extensions;
using StarterKit.Project.App.Shared.Security;
using StarterKit.Project.Configuration;
using StarterKit.Project.EntityFrameworkCore.Repositories;
using StarterKit.Project.EntityFrameworkCore;
using StarterKit.Project.EntityFrameworkCore.Seed;

namespace StarterKit.Project.Web.Host.Startup
{
    [DependsOn(
       typeof(ProjectWebCoreModule))]
    public class ProjectWebHostModule: AbpModule
    {
        private readonly IWebHostEnvironment _env;
        private readonly IConfigurationRoot _appConfiguration;

        public ProjectWebHostModule(IWebHostEnvironment env, ProjectEntityFrameworkModule entityFrameworkModule)
        {
            _env = env;
            _appConfiguration = env.GetAppConfiguration();

            // El seed usa la configuración de ESTE proceso (misma que el resto del host), no otro archivo.
            entityFrameworkModule.AdminPassword = _appConfiguration[AdminSeedSettings.ConfigurationKey];
            entityFrameworkModule.SeedDemoData = _appConfiguration[DemoSeedSettings.SeedDemoDataKey];
            entityFrameworkModule.DemoUserPassword = _appConfiguration[DemoSeedSettings.DemoUserPasswordKey];
            entityFrameworkModule.EncryptionKey = _appConfiguration[FieldEncryptionConsts.ConfigurationKey];
            entityFrameworkModule.CommandTimeout = _appConfiguration[StoredProcedureOptions.ConfigurationKey];
        }

        public override void PreInitialize()
        {
            PassPhraseConfigurer.Configure(Configuration, _appConfiguration);
        }

        public override void Initialize()
        {
            IocManager.RegisterAssemblyByConvention(typeof(ProjectWebHostModule).GetAssembly());
        }

        public override void PostInitialize()
        {
            // Sólo en el host web (no en el Migrator ni en las pruebas): cierre periódico de sesiones de punto abandonadas.
            IocManager.Resolve<Abp.Threading.BackgroundWorkers.IBackgroundWorkerManager>()
                .Add(IocManager.Resolve<StarterKit.Project.App.Attention.DeskSessions.StaleDeskSessionWorker>());
            IocManager.Resolve<Abp.Threading.BackgroundWorkers.IBackgroundWorkerManager>()
                .Add(IocManager.Resolve<StarterKit.Project.App.Memberships.Memberships.ExpiredMembershipWorker>());
        }
    }
}
