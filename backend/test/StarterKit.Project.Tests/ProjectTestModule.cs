using System;
using Castle.MicroKernel.Registration;
using NSubstitute;
using Abp.AutoMapper;
using Abp.Dependency;
using Abp.Modules;
using Abp.Configuration.Startup;
using Abp.Net.Mail;
using Abp.TestBase;
using Abp.Zero.Configuration;
using Abp.Zero.EntityFrameworkCore;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Dashboard;
using StarterKit.Project.App.Security.Menus;
using StarterKit.Project.App.Security.Welcome;
using StarterKit.Project.Configuration;
using StarterKit.Project.EntityFrameworkCore;
using StarterKit.Project.Tests.DependencyInjection;
using StarterKit.Project.Tests.Fakes;

namespace StarterKit.Project.Tests
{
    [DependsOn(
        typeof(ProjectApplicationModule),
        typeof(ProjectEntityFrameworkModule),
        typeof(AbpTestBaseModule)
        )]
    public class ProjectTestModule : AbpModule
    {
        public ProjectTestModule(ProjectEntityFrameworkModule abpProjectNameEntityFrameworkModule)
        {
            abpProjectNameEntityFrameworkModule.SkipDbContextRegistration = true;
            abpProjectNameEntityFrameworkModule.SkipDbSeed = true;
            abpProjectNameEntityFrameworkModule.EncryptionKey = TestEncryption.Key;
        }

        public override void PreInitialize()
        {
            PassPhraseConfigurer.Apply(Configuration, "test-passphrase-not-secret");

            Configuration.UnitOfWork.Timeout = TimeSpan.FromMinutes(30);
            Configuration.UnitOfWork.IsTransactional = false;

            // Disable static mapper usage since it breaks unit tests (see https://github.com/aspnetboilerplate/aspnetboilerplate/issues/2052)
            Configuration.Modules.AbpAutoMapper().UseStaticMapper = false;

            Configuration.BackgroundJobs.IsJobExecutionEnabled = false;

            // Use database for language management
            Configuration.Modules.Zero().LanguageManagement.EnableDbLocalization();

            RegisterFakeService<AbpZeroDbMigrator<ProjectDbContext>>();

            Configuration.ReplaceService<IEmailSender, NullEmailSender>(DependencyLifeStyle.Transient);

            // Las funciones SQL no existen en InMemory: los puertos Sql* se reemplazan por fakes (una instancia por prueba).
            Configuration.ReplaceService<ITicketCodeGenerator, FakeTicketCodeGenerator>(DependencyLifeStyle.Singleton);
            Configuration.ReplaceService<IMenuQueries, FakeMenuQueries>(DependencyLifeStyle.Singleton);
            Configuration.ReplaceService<IWelcomeQueries, FakeWelcomeQueries>(DependencyLifeStyle.Singleton);
            Configuration.ReplaceService<IDashboardQueries, FakeDashboardQueries>(DependencyLifeStyle.Singleton);
            Configuration.ReplaceService<IDeskSessionMaintenance, FakeDeskSessionMaintenance>(DependencyLifeStyle.Singleton);

            // Reloj de negocio controlable (Advance) en lugar de America/Guayaquil real.
            Configuration.ReplaceService<StarterKit.Project.App.Shared.Time.IBusinessClock, StarterKit.Project.Tests.App.Shared.FakeBusinessClock>(DependencyLifeStyle.Singleton);
        }

        public override void Initialize()
        {
            ServiceCollectionRegistrar.Register(IocManager);
        }

        private void RegisterFakeService<TService>() where TService : class
        {
            IocManager.IocContainer.Register(
                Component.For<TService>()
                    .UsingFactoryMethod(() => Substitute.For<TService>())
                    .LifestyleSingleton()
            );
        }
    }
}
