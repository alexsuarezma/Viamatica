using Castle.MicroKernel.Registration;
using Abp.EntityFrameworkCore.Configuration;
using Abp.Modules;
using Abp.Reflection.Extensions;
using Abp.Zero.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.EntityFrameworkCore.Logging;
using StarterKit.Project.EntityFrameworkCore.Seed;

namespace StarterKit.Project.EntityFrameworkCore
{
    [DependsOn(
        typeof(ProjectCoreModule), 
        typeof(AbpZeroCoreEntityFrameworkCoreModule))]
    public class ProjectEntityFrameworkModule : AbpModule
    {
        /* Used it tests to skip dbcontext registration, in order to use in-memory database of EF Core */
        public bool SkipDbContextRegistration { get; set; }

        public bool SkipDbSeed { get; set; }

        public override void PreInitialize()
        {
            if (!SkipDbContextRegistration)
            {
                Configuration.Modules.AbpEfCore().AddDbContext<ProjectDbContext>(options =>
                {
                    // Auditoría de CUD a Serilog (categoría Audit)
                    options.DbContextOptions.AddInterceptors(IocManager.Resolve<EntityChangeLoggingInterceptor>());

                    if (options.ExistingConnection != null)
                    {
                        ProjectDbContextConfigurer.Configure(options.DbContextOptions, options.ExistingConnection);
                    }
                    else
                    {
                        ProjectDbContextConfigurer.Configure(options.DbContextOptions, options.ConnectionString);
                    }
                });
            }
        }

        /// <summary>
        /// Contraseña del administrador leída de la configuración del proceso anfitrión (Migrator / Web.Host).
        /// </summary>
        public string AdminPassword { get; set; }

        public override void Initialize()
        {
            IocManager.IocContainer.Register(
                Component.For<AdminSeedSettings>().Instance(new AdminSeedSettings(AdminPassword)));

            IocManager.RegisterAssemblyByConvention(typeof(ProjectEntityFrameworkModule).GetAssembly());
        }

        public override void PostInitialize()
        {
            if (!SkipDbSeed)
            {
                SeedHelper.SeedHostDb(IocManager);
            }
        }
    }
}
