using System;
using System.Collections.Generic;
using System.Linq;
using Abp.Authorization.Roles;
using Abp.Zero.Configuration;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Shouldly;
using Xunit;
using StarterKit.Project.App.Attention.AttentionStatuses;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;
using StarterKit.Project.EntityFrameworkCore;
using StarterKit.Project.EntityFrameworkCore.Seed;
using StarterKit.Project.EntityFrameworkCore.Seed.Demo;
using StarterKit.Project.EntityFrameworkCore.Seed.Menus;
using StarterKit.Project.EntityFrameworkCore.Seed.Tenants;

namespace StarterKit.Project.Tests.Seed
{
    public class SeedData_Tests : ProjectTestBase
    {
        // Contraseña de prueba fija (cumple UserValidationRules); no es un secreto.
        private const string DemoPassword = "Demo.Test2024!";

        [Fact]
        public void Catalogos_completos_y_seed_idempotente()
        {
            RunSeed();
            var first = Snapshot();
            RunSeed();
            var second = Snapshot();

            second.ShouldBe(first);
            UsingDbContext(null, context =>
            {
                context.UserStatuses.IgnoreQueryFilters().Select(s => s.Id).OrderBy(x => x).ToList()
                    .ShouldBe(new[] { "ACT", "BLO", "INA", "PEN", "REC" });
                context.AttentionTypes.IgnoreQueryFilters().Select(s => s.Id).OrderBy(x => x).ToList()
                    .ShouldBe(new[] { "CAN", "CFP", "CPL", "INS", "PAG" });
                context.AttentionStatuses.IgnoreQueryFilters().OrderBy(s => s.Id).Select(s => s.Id + ":" + s.Code).ToList()
                    .ShouldBe(new[] { "1:PEN", "2:ATE", "3:FIN", "4:ANU" });
                context.MembershipStatuses.IgnoreQueryFilters().Select(s => s.Id).OrderBy(x => x).ToList()
                    .ShouldBe(new[] { "ACT", "CAN", "CPL", "REE", "VEN" });
                context.PaymentMethods.IgnoreQueryFilters().OrderBy(s => s.Id).Select(s => s.Id).ToList()
                    .ShouldBe(new[] { 1, 2, 3, 4, 5 });

                context.UserStatuses.IgnoreQueryFilters().All(s => s.IsSystem).ShouldBeTrue();
                context.AttentionTypes.IgnoreQueryFilters().All(s => s.IsSystem).ShouldBeTrue();
                context.AttentionStatuses.IgnoreQueryFilters().All(s => s.IsSystem).ShouldBeTrue();
                context.MembershipStatuses.IgnoreQueryFilters().All(s => s.IsSystem).ShouldBeTrue();
                context.PaymentMethods.IgnoreQueryFilters().All(s => s.IsSystem && s.IsActive).ShouldBeTrue();
            });
        }

        [Fact]
        public void Catalogo_de_sistema_borrado_se_restaura_sin_pisar_la_descripcion()
        {
            UsingDbContext(null, context =>
            {
                var status = context.UserStatuses.IgnoreQueryFilters().Single(s => s.Id == UserStatusIds.Active);
                status.Rename("Activo (editado)");
                status.IsDeleted = true;
                var attention = context.AttentionStatuses.IgnoreQueryFilters().Single(s => s.Id == AttentionStatusIds.Pending);
                attention.Rename("En espera");
            });

            RunSeed();

            UsingDbContext(null, context =>
            {
                var status = context.UserStatuses.IgnoreQueryFilters().Single(s => s.Id == UserStatusIds.Active);
                status.IsDeleted.ShouldBeFalse();
                status.Description.ShouldBe("Activo (editado)");
                context.AttentionStatuses.IgnoreQueryFilters().Single(s => s.Id == AttentionStatusIds.Pending)
                    .Description.ShouldBe("En espera");
            });
        }

        [Fact]
        public void Roles_estaticos_con_nombre_para_mostrar_y_sin_rol_por_defecto()
        {
            RunSeed();

            UsingDbContext(null, context =>
            {
                var roles = context.Roles.IgnoreQueryFilters().Where(r => r.TenantId == 1).ToList();
                roles.Single(r => r.Name == StaticRoleNames.Tenants.Admin).DisplayName.ShouldBe("Administrador");
                roles.Single(r => r.Name == StaticRoleNames.Tenants.Supervisor).DisplayName.ShouldBe("Supervisor");
                roles.Single(r => r.Name == StaticRoleNames.Tenants.Advisor).DisplayName.ShouldBe("Asesor");
                roles.Where(r => StaticRoleNames.Tenants.All.Contains(r.Name)).ShouldAllBe(r => r.IsStatic && !r.IsDefault);
            });
        }

        [Theory]
        [InlineData(StaticRoleNames.Tenants.Admin, 47)]
        [InlineData(StaticRoleNames.Tenants.Supervisor, 14)]
        [InlineData(StaticRoleNames.Tenants.Advisor, 20)]
        public void Cada_rol_estatico_queda_exactamente_con_la_matriz(string roleName, int expectedCount)
        {
            RunSeed();

            var granted = GrantedPermissions(roleName);
            granted.Count.ShouldBe(expectedCount);
            granted.ShouldBe(RolePermissionMatrix.GetGrantedPermissions(roleName).OrderBy(x => x, StringComparer.Ordinal).ToList());
        }

        [Fact]
        public void Sync_revoca_permisos_extra_corrige_denegados_y_borra_huerfanos()
        {
            UsingDbContext(null, context =>
            {
                var roles = context.Roles.IgnoreQueryFilters().Where(r => r.TenantId == 1).ToDictionary(r => r.Name, r => r.Id);
                // Lo que dejaba el "grant all" de la plantilla: el Admin con Turnos y Socios.
                AddGrant(context, roles[StaticRoleNames.Tenants.Admin], PermissionNames.Pages_Attention_Tickets, true);
                AddGrant(context, roles[StaticRoleNames.Tenants.Admin], PermissionNames.Pages_Members_Members, true);
                // Huérfanos de la plantilla.
                AddGrant(context, roles[StaticRoleNames.Tenants.Supervisor], "Pages.Users", true);
                AddGrant(context, roles[StaticRoleNames.Tenants.Admin], "Pages.Roles", true);
                // Un permiso de la matriz denegado a mano y uno duplicado.
                var advisorGrant = context.Permissions.IgnoreQueryFilters().OfType<RolePermissionSetting>()
                    .First(p => p.RoleId == roles[StaticRoleNames.Tenants.Advisor] && p.Name == PermissionNames.Pages_Members);
                advisorGrant.IsGranted = false;
                AddGrant(context, roles[StaticRoleNames.Tenants.Advisor], PermissionNames.Pages_Attention, true);
            });

            RunSeed();

            foreach (var roleName in RolePermissionMatrix.RoleNames)
            {
                GrantedPermissions(roleName).ShouldBe(
                    RolePermissionMatrix.GetGrantedPermissions(roleName).OrderBy(x => x, StringComparer.Ordinal).ToList());
            }

            UsingDbContext(null, context =>
            {
                var all = context.Permissions.IgnoreQueryFilters().OfType<RolePermissionSetting>().ToList();
                all.ShouldNotContain(p => p.Name == "Pages.Users" || p.Name == "Pages.Roles");
                all.ShouldAllBe(p => RolePermissionSyncBuilder.AllPermissionNames.Contains(p.Name));
            });
        }

        [Fact]
        public void Menu_por_rol_segun_el_modelo()
        {
            RunSeed();

            var admin = MenuNames(StaticRoleNames.Tenants.Admin);
            var supervisor = MenuNames(StaticRoleNames.Tenants.Supervisor);
            var advisor = MenuNames(StaticRoleNames.Tenants.Advisor);

            admin.ShouldNotContain("Menu.Tickets");
            admin.ShouldNotContain("Menu.Members");
            admin.ShouldNotContain("Menu.MemberService");
            admin.ShouldContain("Menu.Dashboard");
            admin.ShouldContain("Menu.Catalogs");
            advisor.ShouldContain("Menu.MemberService");
            advisor.ShouldContain("Menu.Members");
            advisor.ShouldContain("Menu.Attention");
            advisor.ShouldNotContain("Menu.Security");
            supervisor.ShouldContain("Menu.Tickets");
            supervisor.ShouldNotContain("Menu.Catalogs");

            var expected = MenuCreator.RolesByMenu();
            foreach (var (roleName, names) in new[] { (StaticRoleNames.Tenants.Admin, admin), (StaticRoleNames.Tenants.Supervisor, supervisor), (StaticRoleNames.Tenants.Advisor, advisor) })
            {
                names.ShouldBe(expected.Where(e => e.Value.Contains(roleName)).Select(e => e.Key).OrderBy(x => x, StringComparer.Ordinal).ToList());
            }

            UsingDbContext(null, context =>
            {
                var menus = context.Menus.ToList();
                menus.Count.ShouldBe(18);
                menus.ShouldAllBe(m => m.Icon.StartsWith("ki-outline ki-"));
                var security = menus.Single(m => m.Name == "Menu.Security");
                menus.Single(m => m.Name == "Menu.Users").ParentId.ShouldBe(security.Id);
                menus.Single(m => m.Name == "Menu.Tickets").PermissionName.ShouldBe(PermissionNames.Pages_Attention_Tickets);
            });
        }

        [Fact]
        public void Reejecutar_el_seed_no_repone_menus_quitados_por_el_admin()
        {
            RunSeed();
            UsingDbContext(null, context =>
            {
                var adminRoleId = context.Roles.IgnoreQueryFilters().Single(r => r.TenantId == 1 && r.Name == StaticRoleNames.Tenants.Admin).Id;
                var dashboardId = context.Menus.Single(m => m.Name == "Menu.Dashboard").Id;
                context.RoleMenus.Remove(context.RoleMenus.Single(rm => rm.RoleId == adminRoleId && rm.MenuId == dashboardId));
            });

            RunSeed();

            UsingDbContext(null, context =>
                context.RoleMenus.IgnoreQueryFilters().Count(rm => rm.IsDeleted).ShouldBe(1));
            MenuNames(StaticRoleNames.Tenants.Admin).ShouldNotContain("Menu.Dashboard");
        }

        [Fact]
        public void Settings_de_lockout_5_intentos_900_segundos()
        {
            RunSeed();
            RunSeed();

            UsingDbContext(null, context =>
            {
                string Value(string name) => context.Settings.IgnoreQueryFilters()
                    .Single(s => s.Name == name && s.TenantId == 1 && s.UserId == null).Value;

                Value(AbpZeroSettingNames.UserManagement.UserLockOut.IsEnabled).ShouldBe("true");
                Value(AbpZeroSettingNames.UserManagement.UserLockOut.MaxFailedAccessAttemptsBeforeLockout).ShouldBe("5");
                Value(AbpZeroSettingNames.UserManagement.UserLockOut.DefaultAccountLockoutSeconds).ShouldBe("900");
            });
        }

        [Fact]
        public void Administrador01_queda_activo()
        {
            RunSeed();

            UsingDbContext(null, context =>
            {
                var admin = context.Users.IgnoreQueryFilters().Single(u => u.TenantId == 1 && u.UserName == StaticUserNames.Admin);
                admin.StatusId.ShouldBe(UserStatusIds.Active);
                admin.IsActive.ShouldBeTrue();
            });
        }

        [Fact]
        public void Sin_bandera_no_se_crean_datos_demo()
        {
            RunSeed(new DemoSeedSettings(false, DemoPassword));

            UsingDbContext(null, context =>
            {
                context.FrontDesks.Count().ShouldBe(0);
                context.Plans.Count().ShouldBe(0);
                context.Members.Count().ShouldBe(0);
                context.Users.IgnoreQueryFilters().Any(u => u.UserName == DemoDataCreator.SupervisorUserName).ShouldBeFalse();
            });
        }

        [Fact]
        public void Con_bandera_y_contrasena_se_crea_la_demo_completa_e_idempotente()
        {
            var settings = new DemoSeedSettings(true, DemoPassword);
            RunSeed(settings);
            RunSeed(settings);

            UsingDbContext(null, context =>
            {
                var users = context.Users.IgnoreQueryFilters()
                    .Where(u => u.TenantId == 1 && new[] { DemoDataCreator.SupervisorUserName, DemoDataCreator.Advisor1UserName, DemoDataCreator.Advisor2UserName }.Contains(u.UserName))
                    .ToList();
                users.Count.ShouldBe(3);
                users.ShouldAllBe(u => u.StatusId == UserStatusIds.Active && u.IsActive && u.IsLockoutEnabled);
                users.ShouldAllBe(u => UserValidationRules.IsValidUserName(u.UserName));
                users.Select(u => u.EmailAddress).Distinct().Count().ShouldBe(3);
                users.Select(u => u.Identification).Distinct().Count().ShouldBe(3);

                RoleOf(context, DemoDataCreator.SupervisorUserName).ShouldBe(StaticRoleNames.Tenants.Supervisor);
                RoleOf(context, DemoDataCreator.Advisor1UserName).ShouldBe(StaticRoleNames.Tenants.Advisor);
                RoleOf(context, DemoDataCreator.Advisor2UserName).ShouldBe(StaticRoleNames.Tenants.Advisor);

                var desks = context.FrontDesks.Include(d => d.UserDesks).OrderBy(d => d.Name).ToList();
                desks.Select(d => d.Name).ShouldBe(DemoDataCreator.DeskNames);
                var advisor1 = users.Single(u => u.UserName == DemoDataCreator.Advisor1UserName).Id;
                var advisor2 = users.Single(u => u.UserName == DemoDataCreator.Advisor2UserName).Id;
                desks[0].UserDesks.Select(d => d.UserId).ShouldBe(new[] { advisor1 });
                desks[1].UserDesks.Select(d => d.UserId).ShouldBe(new[] { advisor2 });
                desks[2].UserDesks.ShouldBeEmpty();

                var plans = context.Plans.Include(p => p.Benefits).ToList();
                plans.Select(p => p.Name + ":" + p.DurationMonths).OrderBy(x => x).ShouldBe(new[] { "Anual:12", "Mensual:1", "Trimestral:3" });
                plans.ShouldAllBe(p => p.Benefits.Count >= 2 && p.Benefits.Count <= 4 && p.Price > 0);

                var members = context.Members.ToList();
                members.Count.ShouldBe(5);
                members.Select(m => m.Identification.Value).Distinct().Count().ShouldBe(5);
            });
        }

        [Fact]
        public void Con_bandera_sin_contrasena_no_crea_usuarios_pero_si_el_resto_y_advierte()
        {
            var events = new List<LogEvent>();
            var logger = new LoggerConfiguration().WriteTo.Sink(new ListSink(events)).CreateLogger();

            UsingDbContext(null, context =>
            {
                context.SuppressAutoSetTenantId = true;
                new DemoDataCreator(context, 1, new DemoSeedSettings(true, null), logger).Create();
            });

            events.ShouldContain(e => e.Level == LogEventLevel.Warning);
            UsingDbContext(null, context =>
            {
                context.Users.IgnoreQueryFilters().Any(u => u.UserName.StartsWith("asesor") || u.UserName == DemoDataCreator.SupervisorUserName).ShouldBeFalse();
                context.FrontDesks.Count().ShouldBe(3);
                context.UserDesks.Count().ShouldBe(0);
                context.Plans.Count().ShouldBe(3);
                context.Members.Count().ShouldBe(5);
            });
        }

        [Fact]
        public void Contrasena_demo_invalida_falla_sin_exponer_el_valor()
        {
            const string weak = "debil";
            var ex = Should.Throw<InvalidOperationException>(() => RunSeed(new DemoSeedSettings(true, weak)));
            ex.Message.ShouldContain("App:DemoUserPassword");
            ex.Message.ShouldNotContain(weak);
        }

        [Theory]
        [InlineData("true", true)]
        [InlineData("True", true)]
        [InlineData("false", false)]
        [InlineData("si", false)]
        [InlineData(null, false)]
        public void Bandera_demo_se_interpreta_como_bool(string raw, bool expected)
        {
            DemoSeedSettings.FromConfiguration(raw, null).SeedDemoData.ShouldBe(expected);
        }

        private void RunSeed(DemoSeedSettings demo = null)
        {
            UsingDbContext(null, (ProjectDbContext context) =>
            {
                context.SuppressAutoSetTenantId = true;
                SeedHelper.SeedHostDb(context, TestAdminPassword, demoSettings: demo);
            });
        }

        private string Snapshot()
        {
            return UsingDbContext(null, context => string.Join("|",
                context.UserStatuses.IgnoreQueryFilters().Count(),
                context.AttentionTypes.IgnoreQueryFilters().Count(),
                context.AttentionStatuses.IgnoreQueryFilters().Count(),
                context.MembershipStatuses.IgnoreQueryFilters().Count(),
                context.PaymentMethods.IgnoreQueryFilters().Count(),
                context.Roles.IgnoreQueryFilters().Count(),
                context.Permissions.IgnoreQueryFilters().Count(),
                context.Menus.IgnoreQueryFilters().Count(),
                context.RoleMenus.IgnoreQueryFilters().Count(),
                context.Settings.IgnoreQueryFilters().Count(),
                context.Users.IgnoreQueryFilters().Count()));
        }

        private List<string> GrantedPermissions(string roleName)
        {
            return UsingDbContext(null, context =>
            {
                var roleId = context.Roles.IgnoreQueryFilters().Single(r => r.TenantId == 1 && r.Name == roleName).Id;
                return context.Permissions.IgnoreQueryFilters().OfType<RolePermissionSetting>()
                    .Where(p => p.RoleId == roleId && p.IsGranted)
                    .Select(p => p.Name)
                    .ToList()
                    .OrderBy(x => x, StringComparer.Ordinal)
                    .ToList();
            });
        }

        private List<string> MenuNames(string roleName)
        {
            return UsingDbContext(null, context =>
            {
                var roleId = context.Roles.IgnoreQueryFilters().Single(r => r.TenantId == 1 && r.Name == roleName).Id;
                var menuIds = context.RoleMenus.Where(rm => rm.RoleId == roleId && !rm.IsDeleted).Select(rm => rm.MenuId).ToList();
                return context.Menus.Where(m => menuIds.Contains(m.Id) && !m.IsDeleted).Select(m => m.Name).ToList()
                    .OrderBy(x => x, StringComparer.Ordinal)
                    .ToList();
            });
        }

        private static string RoleOf(ProjectDbContext context, string userName)
        {
            var userId = context.Users.IgnoreQueryFilters().Single(u => u.TenantId == 1 && u.UserName == userName).Id;
            return context.UserRoles.IgnoreQueryFilters()
                .Where(ur => ur.UserId == userId)
                .Join(context.Roles.IgnoreQueryFilters(), ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                .Single();
        }

        private static void AddGrant(ProjectDbContext context, int roleId, string name, bool isGranted)
        {
            context.Permissions.Add(new RolePermissionSetting { TenantId = 1, RoleId = roleId, Name = name, IsGranted = isGranted });
        }

        private class ListSink : ILogEventSink
        {
            private readonly List<LogEvent> _list;
            public ListSink(List<LogEvent> list) => _list = list;
            public void Emit(LogEvent logEvent) => _list.Add(logEvent);
        }
    }
}
