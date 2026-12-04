using System;
using System.Linq;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Abp.Authorization;
using Abp.Authorization.Roles;
using Abp.Authorization.Users;
using Abp.MultiTenancy;
using StarterKit.Project.Authorization;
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
            // Admin role

            var adminRole = _context.Roles.IgnoreQueryFilters().FirstOrDefault(r => r.TenantId == _tenantId && r.Name == StaticRoleNames.Tenants.Admin);
            if (adminRole == null)
            {
                adminRole = _context.Roles.Add(new Role(_tenantId, StaticRoleNames.Tenants.Admin, StaticRoleNames.Tenants.Admin) { IsStatic = true }).Entity;
                _context.SaveChanges();
            }

            // Grant all permissions to admin role

            var grantedPermissions = _context.Permissions.IgnoreQueryFilters()
                .OfType<RolePermissionSetting>()
                .Where(p => p.TenantId == _tenantId && p.RoleId == adminRole.Id)
                .Select(p => p.Name)
                .ToList();

            var permissions = PermissionFinder
                .GetAllPermissions(new ProjectAuthorizationProvider())
                .Where(p => p.MultiTenancySides.HasFlag(MultiTenancySides.Tenant) &&
                            !grantedPermissions.Contains(p.Name))
                .ToList();

            if (permissions.Any())
            {
                _context.Permissions.AddRange(
                    permissions.Select(permission => new RolePermissionSetting
                    {
                        TenantId = _tenantId,
                        Name = permission.Name,
                        IsGranted = true,
                        RoleId = adminRole.Id
                    })
                );
                _context.SaveChanges();
            }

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

            _context.Users.Add(adminUser);
            _context.SaveChanges();

            EnsureAdminRole(adminUser, adminRole);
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
