using Microsoft.Extensions.Configuration;
using Castle.MicroKernel.Registration;
using Abp.Events.Bus;
using Abp.Modules;
using Abp.Reflection.Extensions;
using StarterKit.Project.App.Shared.Security;
using StarterKit.Project.Configuration;
using StarterKit.Project.EntityFrameworkCore.Repositories;
using StarterKit.Project.EntityFrameworkCore;
using StarterKit.Project.EntityFrameworkCore.Seed;
using StarterKit.Project.Migrator.DependencyInjection;

namespace StarterKit.Project.Migrator
{
    [DependsOn(typeof(ProjectEntityFrameworkModule))]
    public class ProjectMigratorModule : AbpModule
    {
        private readonly IConfigurationRoot _appConfiguration;

        public ProjectMigratorModule(ProjectEntityFrameworkModule abpProjectNameEntityFrameworkModule)
        {
            abpProjectNameEntityFrameworkModule.SkipDbSeed = true;

            _appConfiguration = AppConfigurations.Get(
                typeof(ProjectMigratorModule).GetAssembly().GetDirectoryPathOrNull(),
                AppConfigurations.GetEnvironmentNameOrDefault()
            );

            abpProjectNameEntityFrameworkModule.AdminPassword = _appConfiguration[AdminSeedSettings.ConfigurationKey];
            abpProjectNameEntityFrameworkModule.SeedDemoData = _appConfiguration[DemoSeedSettings.SeedDemoDataKey];
            abpProjectNameEntityFrameworkModule.DemoUserPassword = _appConfiguration[DemoSeedSettings.DemoUserPasswordKey];
            abpProjectNameEntityFrameworkModule.EncryptionKey = _appConfiguration[FieldEncryptionConsts.ConfigurationKey];
            abpProjectNameEntityFrameworkModule.CommandTimeout = _appConfiguration[StoredProcedureOptions.ConfigurationKey];
        }

        public override void PreInitialize()
        {
            PassPhraseConfigurer.Configure(Configuration, _appConfiguration);

            Configuration.DefaultNameOrConnectionString = _appConfiguration.GetConnectionString(
                ProjectConsts.ConnectionStringName
            );

            Configuration.BackgroundJobs.IsJobExecutionEnabled = false;
            Configuration.ReplaceService(
                typeof(IEventBus), 
                () => IocManager.IocContainer.Register(
                    Component.For<IEventBus>().Instance(NullEventBus.Instance)
                )
            );
        }

        public override void Initialize()
        {
            IocManager.RegisterAssemblyByConvention(typeof(ProjectMigratorModule).GetAssembly());
            ServiceCollectionRegistrar.Register(IocManager);
        }
    }
}
