using System.Linq;
using Microsoft.EntityFrameworkCore;
using Abp.Configuration;
using Abp.Localization;
using Abp.MultiTenancy;
using Abp.Net.Mail;
using Abp.Zero.Configuration;
using PasswordComplexity = Abp.Zero.Configuration.AbpZeroSettingNames.UserManagement.PasswordComplexity;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.EntityFrameworkCore.Seed.Host
{
    public class DefaultSettingsCreator
    {
        private readonly ProjectDbContext _context;

        public DefaultSettingsCreator(ProjectDbContext context)
        {
            _context = context;
        }

        public void Create()
        {
            int? tenantId = null;

            if (ProjectConsts.MultiTenancyEnabled == false)
            {
                tenantId = MultiTenancyConsts.DefaultTenantId;
            }

            // Emailing
            AddSettingIfNotExists(EmailSettingNames.DefaultFromAddress, "admin@mydomain.com", tenantId);
            AddSettingIfNotExists(EmailSettingNames.DefaultFromDisplayName, "mydomain.com mailer", tenantId);

            // Languages
            AddSettingIfNotExists(LocalizationSettingNames.DefaultLanguage, "es-EC", tenantId);
            ForceSettingValue(LocalizationSettingNames.DefaultLanguage, "es-EC");

            // Complejidad de contraseña alineada con UserValidationRules (10+, mayúscula, minúscula, dígito, especial)
            var minLength = UserValidationRules.PasswordMinLength.ToString();
            AddSettingIfNotExists(PasswordComplexity.RequiredLength, minLength, tenantId);
            AddSettingIfNotExists(PasswordComplexity.RequireDigit, "true", tenantId);
            AddSettingIfNotExists(PasswordComplexity.RequireLowercase, "true", tenantId);
            AddSettingIfNotExists(PasswordComplexity.RequireNonAlphanumeric, "true", tenantId);
            AddSettingIfNotExists(PasswordComplexity.RequireUppercase, "true", tenantId);

            // Si la plantilla dejó valores más débiles, se endurecen (nunca se relajan los más estrictos)
            UpgradeSetting(PasswordComplexity.RequiredLength, minLength, v => !int.TryParse(v, out var n) || n < UserValidationRules.PasswordMinLength);
            foreach (var name in new[] { PasswordComplexity.RequireDigit, PasswordComplexity.RequireLowercase, PasswordComplexity.RequireNonAlphanumeric, PasswordComplexity.RequireUppercase })
            {
                UpgradeSetting(name, "true", v => v != "true");
            }
        }

        private void UpgradeSetting(string name, string value, System.Func<string, bool> needsUpgrade)
        {
            var settings = _context.Settings.IgnoreQueryFilters()
                .Where(s => s.Name == name && s.UserId == null)
                .ToList()
                .Where(s => needsUpgrade(s.Value))
                .ToList();

            if (!settings.Any())
            {
                return;
            }

            settings.ForEach(s => s.Value = value);
            _context.SaveChanges();
        }

        // Overwrites the value at every level (host, tenant and user) so no other value remains in use.
        private void ForceSettingValue(string name, string value)
        {
            var settings = _context.Settings.IgnoreQueryFilters()
                .Where(s => s.Name == name && s.Value != value)
                .ToList();

            if (!settings.Any())
            {
                return;
            }

            settings.ForEach(s => s.Value = value);
            _context.SaveChanges();
        }

        private void AddSettingIfNotExists(string name, string value, int? tenantId = null)
        {
            if (_context.Settings.IgnoreQueryFilters().Any(s => s.Name == name && s.TenantId == tenantId && s.UserId == null))
            {
                return;
            }

            _context.Settings.Add(new Setting(tenantId, null, name, value));
            _context.SaveChanges();
        }
    }
}
