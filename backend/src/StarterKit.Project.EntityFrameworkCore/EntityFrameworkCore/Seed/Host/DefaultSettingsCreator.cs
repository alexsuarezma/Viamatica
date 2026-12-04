using System.Linq;
using Microsoft.EntityFrameworkCore;
using Abp.Configuration;
using Abp.Localization;
using Abp.MultiTenancy;
using Abp.Net.Mail;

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
