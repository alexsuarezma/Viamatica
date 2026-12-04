using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Abp.Authorization;
using Shouldly;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Roles;
using Xunit;

namespace StarterKit.Project.Tests.Authorization
{
    /// <summary>Coherencia entre PermissionNames, el árbol de ABP, la matriz por rol y la localización (ambos XML).</summary>
    public class PermissionMatrix_Tests : ProjectTestBase
    {
        private static readonly string[] Locales = { "Project.xml", "Project-es-EC.xml" };

        [Fact]
        public void Cada_constante_esta_en_el_arbol_y_viceversa()
        {
            var defined = DefinedPermissions();
            var constants = PermissionConstants();

            constants.Except(defined).ShouldBeEmpty("constantes sin nodo en ProjectAuthorizationProvider");
            defined.Where(p => p.StartsWith("Pages.")).Except(constants).ShouldBeEmpty("nodos sin constante en PermissionNames");
        }

        [Fact]
        public void Permisos_de_la_plantilla_retirados()
        {
            DefinedPermissions().ShouldNotContain("Pages.Users");
            DefinedPermissions().ShouldNotContain("Pages.Users.Activation");
            DefinedPermissions().ShouldNotContain("Pages.Roles");
        }

        [Fact]
        public void La_matriz_solo_usa_permisos_definidos_y_cubre_todos()
        {
            var defined = DefinedPermissions();
            var granted = RolePermissionMatrix.RoleNames.SelectMany(RolePermissionMatrix.GetGrantedPermissions).ToHashSet();

            granted.Except(defined).ShouldBeEmpty("la matriz usa permisos inexistentes");
            defined.Except(granted).ShouldBeEmpty("permisos que ningún rol tiene");
            RolePermissionMatrix.RoleNames.ShouldBe(StaticRoleNames.Tenants.All, ignoreOrder: true);
        }

        [Fact]
        public void Admin_sin_procesos_de_atencion_ni_socios()
        {
            var admin = RolePermissionMatrix.GetGrantedPermissions(StaticRoleNames.Tenants.Admin);

            admin.ShouldNotContain(p =>
                p.StartsWith(PermissionNames.Pages_Attention_Tickets) ||
                p.StartsWith(PermissionNames.Pages_Attention_DeskAssignments) ||
                p.StartsWith(PermissionNames.Pages_Attention_DeskSessions) ||
                p.StartsWith(PermissionNames.Pages_Attention_Attentions) ||
                p == PermissionNames.Pages_Members ||
                p.StartsWith(PermissionNames.Pages_Members + ".") ||
                p.StartsWith(PermissionNames.Pages_Memberships_Memberships) ||
                p.StartsWith(PermissionNames.Pages_Memberships_Payments));

            admin.ShouldContain(PermissionNames.Pages_Attention_FrontDesks);
            admin.ShouldContain(PermissionNames.Pages_Memberships_Plans);
            admin.ShouldContain(PermissionNames.Pages_Dashboard);
        }

        [Theory]
        [InlineData(PermissionNames.Pages_Security_UserSessions)]
        [InlineData(PermissionNames.Pages_Security_UserSessions_ChangeStatus)]
        [InlineData(PermissionNames.Pages_Security_Users_Approve)]
        [InlineData(PermissionNames.Pages_Security_Users_ChangeStatus)]
        [InlineData(PermissionNames.Pages_Dashboard)]
        public void Permisos_solo_del_admin(string permission)
        {
            RolePermissionMatrix.IsGranted(StaticRoleNames.Tenants.Admin, permission).ShouldBeTrue();
            RolePermissionMatrix.IsGranted(StaticRoleNames.Tenants.Supervisor, permission).ShouldBeFalse();
            RolePermissionMatrix.IsGranted(StaticRoleNames.Tenants.Advisor, permission).ShouldBeFalse();
        }

        [Fact]
        public void Supervisor_crea_pero_no_edita_ni_aprueba_usuarios()
        {
            var supervisor = StaticRoleNames.Tenants.Supervisor;
            RolePermissionMatrix.IsGranted(supervisor, PermissionNames.Pages_Security_Users_Create).ShouldBeTrue();
            RolePermissionMatrix.IsGranted(supervisor, PermissionNames.Pages_Security_Users_Import).ShouldBeTrue();
            RolePermissionMatrix.IsGranted(supervisor, PermissionNames.Pages_Security_Users_Edit).ShouldBeFalse();
            RolePermissionMatrix.IsGranted(supervisor, PermissionNames.Pages_Security_Users_Delete).ShouldBeFalse();
            RolePermissionMatrix.IsGranted(supervisor, PermissionNames.Pages_Attention_Attentions).ShouldBeFalse();
        }

        [Fact]
        public void Matriz_completa_segun_el_contrato()
        {
            var defined = DefinedPermissions();

            // Admin: todo menos procesos de atención y socios (S-08).
            string[] adminExcluded =
            {
                PermissionNames.Pages_Attention_Tickets, PermissionNames.Pages_Attention_DeskAssignments,
                PermissionNames.Pages_Attention_DeskSessions, PermissionNames.Pages_Attention_Attentions,
                PermissionNames.Pages_Members, PermissionNames.Pages_Memberships_Memberships, PermissionNames.Pages_Memberships_Payments
            };
            var expectedAdmin = defined.Where(p => !adminExcluded.Any(x => p == x || p.StartsWith(x + "."))).ToHashSet();
            RolePermissionMatrix.GetGrantedPermissions(StaticRoleNames.Tenants.Admin).ShouldBe(expectedAdmin, ignoreOrder: true);

            RolePermissionMatrix.GetGrantedPermissions(StaticRoleNames.Tenants.Supervisor).ShouldBe(new[]
            {
                "Pages.Security", "Pages.Security.Users", "Pages.Security.Users.Create", "Pages.Security.Users.Import",
                "Pages.Attention",
                "Pages.Attention.DeskAssignments", "Pages.Attention.DeskAssignments.Create", "Pages.Attention.DeskAssignments.Delete",
                "Pages.Attention.DeskSessions", "Pages.Attention.DeskSessions.ChangeStatus",
                "Pages.Attention.Tickets", "Pages.Attention.Tickets.Create", "Pages.Attention.Tickets.Edit", "Pages.Attention.Tickets.Delete"
            }, ignoreOrder: true);

            RolePermissionMatrix.GetGrantedPermissions(StaticRoleNames.Tenants.Advisor).ShouldBe(new[]
            {
                "Pages.Attention", "Pages.Attention.DeskSessions",
                "Pages.Attention.Attentions", "Pages.Attention.Attentions.Create", "Pages.Attention.Attentions.Edit",
                "Pages.Members", "Pages.Members.Members", "Pages.Members.Members.Create", "Pages.Members.Members.Edit",
                "Pages.Members.Members.Delete", "Pages.Members.Members.ChangeStatus", "Pages.Members.Members.Import",
                "Pages.Memberships",
                "Pages.Memberships.Memberships", "Pages.Memberships.Memberships.Create", "Pages.Memberships.Memberships.Edit",
                "Pages.Memberships.Memberships.ChangeStatus",
                "Pages.Memberships.Payments", "Pages.Memberships.Payments.Create", "Pages.Memberships.Payments.Delete"
            }, ignoreOrder: true);
        }

        [Fact]
        public void Rol_desconocido_sin_permisos()
        {
            RolePermissionMatrix.GetGrantedPermissions("Otro").ShouldBeEmpty();
            RolePermissionMatrix.GetGrantedPermissions(null).ShouldBeEmpty();
        }

        [Fact]
        public void Cada_permiso_tiene_nombre_en_ambos_idiomas()
        {
            foreach (var locale in Locales)
            {
                var keys = LocalizationKeys(locale);
                var missing = DefinedPermissions()
                    .Select(ProjectAuthorizationProvider.DisplayNameKey)
                    .Where(k => !keys.Contains(k))
                    .ToList();
                missing.ShouldBeEmpty($"faltan en {locale}");
            }
        }

        [Fact]
        public void Cada_regla_de_negocio_tiene_mensaje_en_ambos_idiomas()
        {
            var coreDir = FindCoreProjectDirectory();
            var regex = new Regex("BusinessRuleException\\(\\s*\"(?<key>[A-Za-z]+)\"");
            var usedKeys = Directory.GetFiles(coreDir, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar))
                .SelectMany(f => regex.Matches(File.ReadAllText(f)).Select(m => m.Groups["key"].Value))
                .ToHashSet();

            usedKeys.ShouldNotBeEmpty();
            foreach (var locale in Locales)
            {
                usedKeys.Except(LocalizationKeys(locale)).ShouldBeEmpty($"faltan en {locale}");
            }
        }

        [Fact]
        public void Ambos_xml_tienen_las_mismas_claves()
        {
            var en = LocalizationKeys(Locales[0]);
            var es = LocalizationKeys(Locales[1]);
            es.Except(en).ShouldBeEmpty("claves sólo en es-EC");
            en.Except(es).ShouldBeEmpty("claves sólo en inglés");
        }

        private HashSet<string> DefinedPermissions()
        {
            return Resolve<IPermissionManager>().GetAllPermissions(tenancyFilter: false).Select(p => p.Name).ToHashSet();
        }

        private static HashSet<string> PermissionConstants()
        {
            return typeof(PermissionNames)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue())
                .ToHashSet();
        }

        private static HashSet<string> LocalizationKeys(string fileName)
        {
            var assembly = typeof(ProjectConsts).Assembly;
            var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith(".SourceFiles." + fileName, StringComparison.Ordinal));
            using var stream = assembly.GetManifestResourceStream(resource);
            return XDocument.Load(stream).Descendants("text").Select(t => (string)t.Attribute("name")).ToHashSet();
        }

        private static string FindCoreProjectDirectory()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "src", "StarterKit.Project.Core");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                dir = dir.Parent;
            }

            throw new DirectoryNotFoundException("No se encontró backend/src/StarterKit.Project.Core.");
        }
    }
}
