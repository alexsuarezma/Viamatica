using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Abp.Authorization.Roles;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Roles;

namespace StarterKit.Project.EntityFrameworkCore.Seed.Tenants
{
    /// <summary>
    /// Aplica <see cref="RolePermissionMatrix"/> a los roles estáticos del tenant (reemplaza el "grant all" de la plantilla, S-19):
    /// concede lo que falta y quita lo que sobra, de modo que cada rol estático queda con exactamente una fila concedida por permiso
    /// de la matriz. Además borra, en todos los roles, los grants de permisos que ya no existen (p. ej. <c>Pages.Users</c>,
    /// <c>Pages.Roles</c>). El universo de permisos válidos son las constantes de <see cref="PermissionNames"/>, porque en el seed
    /// no hay <c>IPermissionManager</c>.
    /// </summary>
    public class RolePermissionSyncBuilder
    {
        private static readonly Lazy<HashSet<string>> KnownPermissions = new(LoadKnownPermissions);

        private readonly ProjectDbContext _context;
        private readonly int _tenantId;

        public RolePermissionSyncBuilder(ProjectDbContext context, int tenantId)
        {
            _context = context;
            _tenantId = tenantId;
        }

        /// <summary>Nombres de permiso definidos en <see cref="PermissionNames"/>.</summary>
        public static IReadOnlyCollection<string> AllPermissionNames => KnownPermissions.Value;

        public void Sync()
        {
            RemoveOrphanGrants();

            foreach (var roleName in RolePermissionMatrix.RoleNames)
            {
                var role = _context.Roles.IgnoreQueryFilters()
                    .FirstOrDefault(r => r.TenantId == _tenantId && r.Name == roleName);
                if (role != null)
                {
                    SyncRole(role, RolePermissionMatrix.GetGrantedPermissions(roleName));
                }
            }

            _context.SaveChanges();
        }

        private void SyncRole(Role role, IReadOnlyCollection<string> expected)
        {
            var current = _context.Permissions.IgnoreQueryFilters()
                .OfType<RolePermissionSetting>()
                .Where(p => p.RoleId == role.Id)
                .ToList();

            var kept = new HashSet<string>(StringComparer.Ordinal);
            foreach (var setting in current)
            {
                // Sobra (no está en la matriz) o es un duplicado: se elimina. Sin fila, ABP no concede (StaticRoleDefinition sin grant por defecto).
                if (!expected.Contains(setting.Name) || !kept.Add(setting.Name))
                {
                    _context.Permissions.Remove(setting);
                    continue;
                }

                setting.IsGranted = true;
                setting.TenantId = _tenantId;
            }

            foreach (var name in expected.Where(n => !kept.Contains(n)))
            {
                _context.Permissions.Add(new RolePermissionSetting
                {
                    TenantId = _tenantId,
                    RoleId = role.Id,
                    Name = name,
                    IsGranted = true
                });
            }
        }

        private void RemoveOrphanGrants()
        {
            var known = KnownPermissions.Value.ToList();
            var orphans = _context.Permissions.IgnoreQueryFilters()
                .OfType<RolePermissionSetting>()
                .Where(p => !known.Contains(p.Name))
                .ToList();

            if (orphans.Count > 0)
            {
                _context.Permissions.RemoveRange(orphans);
                _context.SaveChanges();
            }
        }

        private static HashSet<string> LoadKnownPermissions()
        {
            return typeof(PermissionNames)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue())
                .ToHashSet(StringComparer.Ordinal);
        }
    }
}
