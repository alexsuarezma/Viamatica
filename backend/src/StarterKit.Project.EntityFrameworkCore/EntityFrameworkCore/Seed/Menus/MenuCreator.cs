using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Security.Menus;
using P = StarterKit.Project.Authorization.PermissionNames;
using R = StarterKit.Project.Authorization.Roles.StaticRoleNames.Tenants;

namespace StarterKit.Project.EntityFrameworkCore.Seed.Menus
{
    /// <summary>
    /// Menú lateral (modelo de dominio §7.6) y su asignación a los roles estáticos. Es la única fuente del menú: no hay
    /// pantallas ni API de mantenimiento. Idempotente por <see cref="Menu.Name"/> (clave <c>Menu.*</c>): un ítem existente no
    /// se modifica. Los <see cref="RoleMenu"/> se crean sólo para los ítems que este seed agrega. Un grupo se asigna a un rol
    /// si el rol tiene al menos un hijo. Los ítems de <see cref="RetiredNames"/> se dan de baja (borrado lógico).
    /// </summary>
    public class MenuCreator
    {
        private sealed record Item(string Name, string Parent, string Route, string Icon, string Permission, int Order, params string[] Roles);

        private static readonly Item[] Items =
        {
            new("Menu.Welcome", null, "/app/welcome", "ki-outline ki-home", null, 10, R.Admin, R.Supervisor, R.Advisor),
            new("Menu.Dashboard", null, "/app/dashboard", "ki-outline ki-chart-simple", P.Pages_Dashboard, 20, R.Admin),

            new("Menu.Security", null, null, "ki-outline ki-shield-tick", null, 30),
            new("Menu.Users", "Menu.Security", "/app/security/users", "ki-outline ki-profile-user", P.Pages_Security_Users, 31, R.Admin, R.Supervisor),
            new("Menu.Roles", "Menu.Security", "/app/security/roles", "ki-outline ki-security-user", P.Pages_Security_Roles, 32, R.Admin),

            new("Menu.Attention", null, null, "ki-outline ki-people", null, 40),
            new("Menu.FrontDesks", "Menu.Attention", "/app/attention/front-desks", "ki-outline ki-geolocation", P.Pages_Attention_FrontDesks, 41, R.Admin),
            new("Menu.DeskAssignments", "Menu.Attention", "/app/attention/desk-assignments", "ki-outline ki-switch", P.Pages_Attention_DeskAssignments, 42, R.Supervisor),
            new("Menu.Tickets", "Menu.Attention", "/app/attention/tickets", "ki-outline ki-tablet-text-down", P.Pages_Attention_Tickets, 43, R.Supervisor),
            new("Menu.MemberService", "Menu.Attention", "/app/attention/service", "ki-outline ki-message-text-2", P.Pages_Attention_Attentions, 44, R.Advisor),

            new("Menu.Members", null, "/app/members", "ki-outline ki-user-square", P.Pages_Members_Members, 50, R.Advisor),
            new("Menu.Plans", null, "/app/memberships/plans", "ki-outline ki-award", P.Pages_Memberships_Plans, 60, R.Admin),

            new("Menu.Catalogs", null, null, "ki-outline ki-category", null, 70),
            new("Menu.UserStatuses", "Menu.Catalogs", "/app/catalogs/user-statuses", "ki-outline ki-badge", P.Pages_Security_UserStatuses, 71, R.Admin),
            new("Menu.AttentionTypes", "Menu.Catalogs", "/app/catalogs/attention-types", "ki-outline ki-questionnaire-tablet", P.Pages_Attention_AttentionTypes, 72, R.Admin),
            new("Menu.AttentionStatuses", "Menu.Catalogs", "/app/catalogs/attention-statuses", "ki-outline ki-status", P.Pages_Attention_AttentionStatuses, 73, R.Admin),
            new("Menu.MembershipStatuses", "Menu.Catalogs", "/app/catalogs/membership-statuses", "ki-outline ki-medal-star", P.Pages_Memberships_MembershipStatuses, 74, R.Admin),
            new("Menu.PaymentMethods", "Menu.Catalogs", "/app/catalogs/payment-methods", "ki-outline ki-wallet", P.Pages_Memberships_PaymentMethods, 75, R.Admin)
        };

        /// <summary>Ítems que existieron en versiones anteriores y ya no tienen pantalla.</summary>
        private static readonly string[] RetiredNames = { "Menu.Menus", "Menu.UserSessions" };

        private readonly ProjectDbContext _context;
        private readonly int _tenantId;

        public MenuCreator(ProjectDbContext context, int tenantId)
        {
            _context = context;
            _tenantId = tenantId;
        }

        /// <summary>Roles que ven cada ítem según §7.6 (los grupos, por sus hijos). Lo usan también las pruebas.</summary>
        public static IReadOnlyDictionary<string, IReadOnlyCollection<string>> RolesByMenu()
        {
            var result = Items.ToDictionary(i => i.Name, i => (IReadOnlyCollection<string>)i.Roles.ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
            foreach (var group in Items.Where(i => i.Roles.Length == 0))
            {
                result[group.Name] = Items.Where(i => i.Parent == group.Name).SelectMany(i => i.Roles).ToHashSet(StringComparer.Ordinal);
            }

            return result;
        }

        public void Create()
        {
            RetireObsoleteMenus();
            var created = CreateMissingMenus();
            if (created.Count == 0)
            {
                return;
            }

            var roles = _context.Roles.IgnoreQueryFilters()
                .Where(r => r.TenantId == _tenantId && R.All.Contains(r.Name) && !r.IsDeleted)
                .ToDictionary(r => r.Name, r => r.Id, StringComparer.Ordinal);
            var rolesByMenu = RolesByMenu();

            var menuIds = created.Values.ToList();
            var existingLinks = _context.RoleMenus.IgnoreQueryFilters()
                .Where(rm => menuIds.Contains(rm.MenuId) && !rm.IsDeleted)
                .Select(rm => new { rm.RoleId, rm.MenuId })
                .ToList();

            foreach (var (menuName, menuId) in created)
            {
                foreach (var roleName in rolesByMenu[menuName])
                {
                    if (roles.TryGetValue(roleName, out var roleId) &&
                        !existingLinks.Any(l => l.RoleId == roleId && l.MenuId == menuId))
                    {
                        _context.RoleMenus.Add(RoleMenu.Create(roleId, menuId));
                    }
                }
            }

            _context.SaveChanges();
        }

        /// <summary>Da de baja los ítems retirados y sus asignaciones a roles (borrado lógico).</summary>
        private void RetireObsoleteMenus()
        {
            var menus = _context.Menus.Where(m => RetiredNames.Contains(m.Name)).ToList();
            if (menus.Count == 0)
            {
                return;
            }

            var ids = menus.Select(m => m.Id).ToList();
            _context.RoleMenus.RemoveRange(_context.RoleMenus.Where(rm => ids.Contains(rm.MenuId)).ToList());
            _context.Menus.RemoveRange(menus);
            _context.SaveChanges();
        }

        /// <summary>Crea los ítems que faltan (padres antes que hijos) y devuelve Nombre → Id de los creados.</summary>
        private Dictionary<string, int> CreateMissingMenus()
        {
            var names = Items.Select(i => i.Name).ToList();
            var existing = _context.Menus.IgnoreQueryFilters()
                .Where(m => names.Contains(m.Name))
                .ToList()
                .GroupBy(m => m.Name, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.OrderBy(m => m.IsDeleted).ThenBy(m => m.Id).First(), StringComparer.Ordinal);

            var created = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var item in Items.OrderBy(i => i.Parent == null ? 0 : 1))
            {
                if (existing.ContainsKey(item.Name))
                {
                    continue;
                }

                int? parentId = null;
                if (item.Parent != null)
                {
                    if (!existing.TryGetValue(item.Parent, out var parent) || parent.IsDeleted)
                    {
                        // El Admin borró el grupo: no se recrea el hijo colgando de un padre borrado.
                        continue;
                    }

                    parentId = parent.Id;
                }

                var menu = Menu.Create(item.Name, item.Route, item.Icon, item.Permission, parentId, item.Order);
                _context.Menus.Add(menu);
                _context.SaveChanges();

                existing[item.Name] = menu;
                created[item.Name] = menu.Id;
            }

            return created;
        }
    }
}
