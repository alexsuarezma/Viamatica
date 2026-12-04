using Castle.MicroKernel.Registration;
using Abp.EntityFrameworkCore.Configuration;
using Abp.Modules;
using Abp.Reflection.Extensions;
using Abp.Zero.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.EntityFrameworkCore.Logging;
using StarterKit.Project.App.Shared.Security;
using StarterKit.Project.EntityFrameworkCore.Encryption;
using StarterKit.Project.EntityFrameworkCore.Repositories;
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

        /// <summary>Valor crudo de App:SeedDemoData leído por el host ("true" activa los datos demo).</summary>
        public string SeedDemoData { get; set; }

        /// <summary>Contraseña de los usuarios demo (App:DemoUserPassword) leída por el host. Nunca se muestra.</summary>
        public string DemoUserPassword { get; set; }

        /// <summary>Clave maestra de cifrado (Encryption:Key, 32 bytes Base64) leída por el host. Nunca se muestra.</summary>
        public string EncryptionKey { get; set; }

        /// <summary>Valor crudo de App:CommandTimeout (segundos) leído por el host.</summary>
        public string CommandTimeout { get; set; }

        public override void Initialize()
        {
            // Falla al arrancar si la clave falta o no mide 32 bytes.
            var encryptor = new DeterministicAesFieldEncryptor(EncryptionKey);
            FieldEncryptionProvider.Configure(encryptor); // falla si ya había otra clave configurada en el proceso

            IocManager.IocContainer.Register(
                Component.For<IFieldEncryptor>().Instance(encryptor),
                Component.For<StoredProcedureOptions>().Instance(StoredProcedureOptions.FromConfiguration(CommandTimeout)),
                Component.For<AdminSeedSettings>().Instance(new AdminSeedSettings(AdminPassword)),
                Component.For<DemoSeedSettings>().Instance(DemoSeedSettings.FromConfiguration(SeedDemoData, DemoUserPassword)));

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
