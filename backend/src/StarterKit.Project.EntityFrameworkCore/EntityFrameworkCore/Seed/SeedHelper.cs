using System;
using System.Transactions;
using Microsoft.EntityFrameworkCore;
using Abp.Dependency;
using Abp.Domain.Uow;
using Abp.EntityFrameworkCore.Uow;
using Abp.MultiTenancy;
using StarterKit.Project.EntityFrameworkCore.Seed.Host;
using StarterKit.Project.EntityFrameworkCore.Seed.Security;
using StarterKit.Project.EntityFrameworkCore.Seed.StoredProcedures;
using StarterKit.Project.EntityFrameworkCore.Seed.Tenants;

namespace StarterKit.Project.EntityFrameworkCore.Seed
{
    public static class SeedHelper
    {
        public static void SeedHostDb(IIocResolver iocResolver)
        {
            var adminPassword = iocResolver.Resolve<AdminSeedSettings>().AdminPassword;
            WithDbContext<ProjectDbContext>(iocResolver, context => SeedHostDb(context, adminPassword));
        }

        /// <param name="runMaintenance">true sólo en el Migrator: tareas de mantenimiento costosas (p. ej. reparar normalizados de correo).</param>
        public static void SeedHostDb(ProjectDbContext context, string adminPassword, bool runMaintenance = false)
        {
            context.SuppressAutoSetTenantId = true;

            // Funciones/procedimientos SQL (idempotente; sólo Npgsql).
            new StoredProcedureCreator(context).Create();

            // Cifra datos sensibles preexistentes antes de que los demás seeds consulten usuarios.
            new SensitiveDataEncryptionMigrator(context).Run(repairNormalizedEmails: runMaintenance);

            // Elimina de AuditLogs los parámetros sensibles registrados antes de [DisableAuditing].
            new AuditLogSanitizer(context).Run();

            // Host seed
            new InitialHostDbBuilder(context).Create();

            // Default tenant seed (in host database).
            new DefaultTenantBuilder(context).Create();
            new TenantRoleAndUserBuilder(context, 1, adminPassword).Create();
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
