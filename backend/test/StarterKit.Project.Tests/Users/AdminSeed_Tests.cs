using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;
using StarterKit.Project.EntityFrameworkCore;
using StarterKit.Project.EntityFrameworkCore.Seed.Host;
using StarterKit.Project.EntityFrameworkCore.Seed.Tenants;

namespace StarterKit.Project.Tests.Users
{
    public class AdminSeed_Tests : ProjectTestBase
    {
        private const string OtherValidPassword = "Otra.Clave2025#";
        private const string WeakPassword = "debil";

        [Fact]
        public void Seed_crea_administrador01_con_rol_Admin_y_no_deja_admin_antiguo()
        {
            UsingDbContext(context =>
            {
                var admins = context.Users.IgnoreQueryFilters().Where(u => u.TenantId == 1 && u.UserName == StaticUserNames.Admin).ToList();
                admins.Count.ShouldBe(1);

                var roleNames = context.UserRoles.IgnoreQueryFilters()
                    .Where(ur => ur.UserId == admins[0].Id)
                    .Join(context.Roles.IgnoreQueryFilters(), ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                    .ToList();
                roleNames.ShouldContain(StaticRoleNames.Tenants.Admin);

                context.Users.IgnoreQueryFilters().Any(u => u.UserName == StaticUserNames.LegacyAdmin).ShouldBeFalse();
            });
        }

        [Theory]
        [InlineData(OtherValidPassword)]
        [InlineData(null)]
        public void Reejecutar_seed_no_cambia_password_ni_securitystamp_de_administrador01(string configuredPassword)
        {
            var before = GetAdmin(StaticUserNames.Admin);

            RunTenantSeed(configuredPassword);

            var after = GetAdmin(StaticUserNames.Admin);
            after.Id.ShouldBe(before.Id);
            after.Password.ShouldBe(before.Password);
            after.SecurityStamp.ShouldBe(before.SecurityStamp);
        }

        [Fact]
        public void Admin_legado_se_renombra_conservando_id_con_rol_Admin_y_nueva_clave()
        {
            var original = GetAdmin(StaticUserNames.Admin);
            UsingDbContext(context =>
            {
                var user = context.Users.IgnoreQueryFilters().Single(u => u.Id == original.Id);
                user.UserName = StaticUserNames.LegacyAdmin;
                user.SetNormalizedNames();
            });

            RunTenantSeed(OtherValidPassword);

            var renamed = GetAdmin(StaticUserNames.Admin);
            renamed.Id.ShouldBe(original.Id);
            renamed.Password.ShouldNotBe(original.Password);
            renamed.SecurityStamp.ShouldNotBe(original.SecurityStamp);
            UsingDbContext(context =>
            {
                context.Users.IgnoreQueryFilters().Any(u => u.UserName == StaticUserNames.LegacyAdmin).ShouldBeFalse();
                context.UserRoles.IgnoreQueryFilters()
                    .Where(ur => ur.UserId == original.Id)
                    .Join(context.Roles.IgnoreQueryFilters(), ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                    .ToList()
                    .ShouldContain(StaticRoleNames.Tenants.Admin);
            });
        }

        [Theory]
        [InlineData(null, StaticUserNames.LegacyAdmin)]
        [InlineData(WeakPassword, StaticUserNames.LegacyAdmin)]
        [InlineData(null, "otro.usuario")]
        [InlineData(WeakPassword, "otro.usuario")]
        public void Crear_o_renombrar_sin_clave_valida_lanza_InvalidOperation_sin_exponer_el_valor(string configuredPassword, string currentUserName)
        {
            var original = GetAdmin(StaticUserNames.Admin);
            UsingDbContext(context =>
            {
                var user = context.Users.IgnoreQueryFilters().Single(u => u.Id == original.Id);
                user.UserName = currentUserName;
                user.SetNormalizedNames();
            });

            var ex = Should.Throw<InvalidOperationException>(() => RunTenantSeed(configuredPassword));

            if (configuredPassword != null)
            {
                ex.Message.ShouldNotContain(configuredPassword);
            }
        }

        [Fact]
        public void Seed_host_desactiva_admin_host_heredado_de_la_plantilla()
        {
            UsingDbContext(null, context =>
            {
                context.SuppressAutoSetTenantId = true;
                var hostAdmin = new User
                {
                    TenantId = null,
                    UserName = StaticUserNames.LegacyAdmin,
                    Name = "admin",
                    Surname = "admin",
                    EmailAddress = "admin@host.test",
                    Password = "x",
                    IsActive = true,
                    IsEmailConfirmed = true
                };
                hostAdmin.SetNormalizedNames();
                context.Users.Add(hostAdmin);
            });

            UsingDbContext(null, context =>
            {
                context.SuppressAutoSetTenantId = true;
                new HostRoleAndUserCreator(context).Create();
            });

            UsingDbContext(null, context =>
            {
                var hostAdmin = context.Users.IgnoreQueryFilters()
                    .Single(u => u.TenantId == null && u.UserName == StaticUserNames.LegacyAdmin);
                hostAdmin.IsActive.ShouldBeFalse();
                hostAdmin.StatusId.ShouldBe(StarterKit.Project.App.Security.UserStatuses.UserStatusIds.Inactive);
            });
        }

        private User GetAdmin(string userName)
        {
            return UsingDbContext(1, context =>
                context.Users.IgnoreQueryFilters().AsNoTracking().Single(u => u.TenantId == 1 && u.UserName == userName));
        }

        private void RunTenantSeed(string password)
        {
            UsingDbContext(1, (ProjectDbContext context) =>
            {
                context.SuppressAutoSetTenantId = true;
                new TenantRoleAndUserBuilder(context, 1, password).Create();
            });
        }
    }
}
