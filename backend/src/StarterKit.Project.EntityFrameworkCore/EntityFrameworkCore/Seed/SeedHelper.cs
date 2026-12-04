using System;
using System.Transactions;
using Microsoft.EntityFrameworkCore;
using Abp.Dependency;
using Abp.Domain.Uow;
using Abp.EntityFrameworkCore.Uow;
using Abp.MultiTenancy;
using StarterKit.Project.EntityFrameworkCore.Seed.Catalogs;
using StarterKit.Project.EntityFrameworkCore.Seed.Demo;
using StarterKit.Project.EntityFrameworkCore.Seed.Host;
using StarterKit.Project.EntityFrameworkCore.Seed.Menus;
using StarterKit.Project.EntityFrameworkCore.Seed.Security;
using StarterKit.Project.EntityFrameworkCore.Seed.StoredProcedures;
using StarterKit.Project.EntityFrameworkCore.Seed.Tenants;

namespace StarterKit.Project.EntityFrameworkCore.Seed
{
    public static class SeedHelper
    {
        private const int DefaultTenantId = 1;

        public static void SeedHostDb(IIocResolver iocResolver)
        {
            var adminPassword = iocResolver.Resolve<AdminSeedSettings>().AdminPassword;
            var demoSettings = iocResolver.Resolve<DemoSeedSettings>();
            WithDbContext<ProjectDbContext>(iocResolver, context => SeedHostDb(context, adminPassword, demoSettings: demoSettings));
        }

        /// <param name="runMaintenance">true sólo en el Migrator: tareas de mantenimiento costosas (p. ej. reparar normalizados de correo).</param>
        /// <param name="demoSettings">Datos demo (<c>App:SeedDemoData</c>); null = sin demo.</param>
        public static void SeedHostDb(ProjectDbContext context, string adminPassword, bool runMaintenance = false, DemoSeedSettings demoSettings = null)
        {
            context.SuppressAutoSetTenantId = true;

            // Funciones/procedimientos SQL (idempotente; sólo Npgsql).
            new StoredProcedureCreator(context).Create();

            // Cifra datos sensibles preexistentes antes de que los demás seeds consulten usuarios.
            new SensitiveDataEncryptionMigrator(context).Run(repairNormalizedEmails: runMaintenance);

            // Elimina de AuditLogs los parámetros sensibles registrados antes de [DisableAuditing].
            new AuditLogSanitizer(context).Run();

            // Catálogos de sistema antes que cualquier usuario (FK Users.StatusId).
            new CatalogCreator(context).Create();

            // Host seed (incluye settings: complejidad de contraseña y lockout).
            new InitialHostDbBuilder(context).Create();

            // Default tenant seed (in host database): roles estáticos + matriz de permisos + administrador01.
            new DefaultTenantBuilder(context).Create();
            new TenantRoleAndUserBuilder(context, DefaultTenantId, adminPassword).Create();

            // Menú lateral y su asignación a roles (requiere los roles).
            new MenuCreator(context, DefaultTenantId).Create();

            // Datos demo al final (sólo con App:SeedDemoData = true).
            new DemoDataCreator(context, DefaultTenantId, demoSettings).Create();
        }

        private static void WithDbContext<TDbContext>(IIocResolver iocResolver, Action<TDbContext> contextAction)
            where TDbContext : DbContext
        {
            using (var uowManager = iocResolver.ResolveAsDisposable<IUnitOfWorkManager>())
            {
                using (var uow = uowManager.Object.Begin(TransactionScopeOption.Suppress))
                {
                    var context = uowManager.Object.Current.GetDbContext<TDbContext>(MultiTenancySides.Host);

                    contextAction(context);

                    uow.Complete();
                }
            }
        }
    }
}
