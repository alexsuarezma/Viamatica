using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Abp.Authorization.Users;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.EntityFrameworkCore.Seed.Tenants
{
    public class TenantRoleAndUserBuilder
    {
        private readonly ProjectDbContext _context;
        private readonly int _tenantId;
        private readonly string _adminPassword;

        public TenantRoleAndUserBuilder(ProjectDbContext context, int tenantId, string adminPassword = null)
        {
            _context = context;
            _tenantId = tenantId;
            _adminPassword = adminPassword;
        }

        public void Create()
        {
            CreateRolesAndUsers();
        }

        private void CreateRolesAndUsers()
        {
            // Roles estáticos (Admin, Supervisor, Asesor) y sus permisos según RolePermissionMatrix (sin "grant all").
            var roles = EnsureStaticRoles();
            new RolePermissionSyncBuilder(_context, _tenantId).Sync();

            var adminRole = roles[StaticRoleNames.Tenants.Admin];

            // Admin user: administrador01 (renombra el "admin" de la plantilla si aún existe)

            // Nota: la búsqueda ignora filtros, por lo que un administrador01 borrado lógicamente o inactivo
            // se considera "existente" y NO se restaura ni reactiva automáticamente (decisión consciente).
            var users = _context.Users.IgnoreQueryFilters().Where(u => u.TenantId == _tenantId);
            var adminUser = users.FirstOrDefault(u => u.UserName == StaticUserNames.Admin);
            if (adminUser != null)
            {
                // Ya existe: no se toca su contraseña.
                EnsureAdminRole(adminUser, adminRole);
                return;
            }

            var hasher = new PasswordHasher<User>(new OptionsWrapper<PasswordHasherOptions>(new PasswordHasherOptions()));
            var legacyAdmin = users.FirstOrDefault(u => u.UserName == StaticUserNames.LegacyAdmin);
            if (legacyAdmin != null)
            {
                legacyAdmin.UserName = StaticUserNames.Admin;
                if (legacyAdmin.Name == StaticUserNames.LegacyAdmin) legacyAdmin.Name = StaticUserNames.Admin;
                if (legacyAdmin.Surname == StaticUserNames.LegacyAdmin) legacyAdmin.Surname = StaticUserNames.Admin;
                legacyAdmin.SetNormalizedNames();
                legacyAdmin.Password = hasher.HashPassword(legacyAdmin, GetValidAdminPassword());
                // La cuenta tenía la contraseña pública de la plantilla: se invalidan sesiones/tokens previos.
                legacyAdmin.SecurityStamp = Guid.NewGuid().ToString();
                _context.SaveChanges();
                EnsureAdminRole(legacyAdmin, adminRole);
                return;
            }

            adminUser = User.CreateTenantAdminUser(_tenantId, "admin@defaulttenant.com");
            adminUser.Password = hasher.HashPassword(adminUser, GetValidAdminPassword());
            adminUser.IsEmailConfirmed = true;
            adminUser.IsActive = true;
            adminUser.IsLockoutEnabled = true;

            _context.Users.Add(adminUser);
            _context.SaveChanges();

            EnsureAdminRole(adminUser, adminRole);
        }

        private Dictionary<string, Role> EnsureStaticRoles()
        {
            var definitions = new[]
            {
                (Name: StaticRoleNames.Tenants.Admin, DisplayName: StaticRoleNames.Tenants.AdminDisplayName),
                (Name: StaticRoleNames.Tenants.Supervisor, DisplayName: StaticRoleNames.Tenants.SupervisorDisplayName),
                (Name: StaticRoleNames.Tenants.Advisor, DisplayName: StaticRoleNames.Tenants.AdvisorDisplayName)
            };

            var roles = new Dictionary<string, Role>(StringComparer.Ordinal);
            foreach (var (name, displayName) in definitions)
            {
                var role = _context.Roles.IgnoreQueryFilters().FirstOrDefault(r => r.TenantId == _tenantId && r.Name == name);
                if (role == null)
                {
                    // Ningún rol nuevo es "por defecto": el rol de cada usuario se asigna explícitamente (S-07).
                    role = _context.Roles.Add(new Role(_tenantId, name, displayName) { IsStatic = true }).Entity;
                    role.SetNormalizedName();
                }
                else
                {
                    role.IsStatic = true;
                    if (role.IsDeleted)
                    {
                        role.IsDeleted = false;
                        role.DeletionTime = null;
                        role.DeleterUserId = null;
                    }

                    // Sólo se corrige el nombre para mostrar heredado de la plantilla (igual al Name), no uno editado.
                    if (role.DisplayName == role.Name && role.DisplayName != displayName)
                    {
                        role.DisplayName = displayName;
                    }
                }

                roles[name] = role;
            }

            _context.SaveChanges();
            return roles;
        }

        private void EnsureAdminRole(User user, Role adminRole)
        {
            if (_context.UserRoles.IgnoreQueryFilters().Any(ur => ur.UserId == user.Id && ur.RoleId == adminRole.Id))
            {
                return;
            }

            _context.UserRoles.Add(new UserRole(_tenantId, user.Id, adminRole.Id));
            _context.SaveChanges();
        }

        private string GetValidAdminPassword()
        {
            if (string.IsNullOrWhiteSpace(_adminPassword))
            {
                throw new InvalidOperationException(
                    "Falta la contraseña del administrador: defina la configuración 'App:AdminPassword' (variable de entorno App__AdminPassword).");
            }

            if (!UserValidationRules.IsValidPassword(_adminPassword))
            {
                throw new InvalidOperationException(
                    "La contraseña configurada en 'App:AdminPassword' no cumple la regla: 10 a 30 caracteres sin espacios, con mayúscula, minúscula, número y carácter especial.");
            }

            return _adminPassword;
        }
    }
}
