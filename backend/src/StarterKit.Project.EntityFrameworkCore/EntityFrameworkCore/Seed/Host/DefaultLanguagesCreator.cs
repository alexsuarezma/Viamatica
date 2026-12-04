using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Abp.Localization;
using Abp.MultiTenancy;

namespace StarterKit.Project.EntityFrameworkCore.Seed.Host
{
    public class DefaultLanguagesCreator
    {
        public static List<ApplicationLanguage> InitialLanguages => GetInitialLanguages();

        private readonly ProjectDbContext _context;

        private static List<ApplicationLanguage> GetInitialLanguages()
        {
            var tenantId = ProjectConsts.MultiTenancyEnabled ? null : (int?)MultiTenancyConsts.DefaultTenantId;
            return new List<ApplicationLanguage>
            {
                new ApplicationLanguage(tenantId, "es-EC", "Español (Ecuador)", "famfamfam-flags ec")
            };
        }

        public DefaultLanguagesCreator(ProjectDbContext context)
        {
            _context = context;
        }

        public void Create()
        {
            RemoveOtherLanguages();
            CreateLanguages();
        }

        // Only the initial languages are allowed in the platform; any other previously seeded language is removed.
        private void RemoveOtherLanguages()
        {
            var allowedNames = InitialLanguages.Select(l => l.Name).ToList();
            var otherLanguages = _context.Languages.IgnoreQueryFilters()
                .Where(l => !l.IsDeleted && !allowedNames.Contains(l.Name))
                .ToList();

            if (!otherLanguages.Any())
            {
                return;
            }

            _context.Languages.RemoveRange(otherLanguages);
            _context.SaveChanges();
        }

        private void CreateLanguages()
        {
            foreach (var language in InitialLanguages)
            {
                AddLanguageIfNotExists(language);
            }
        }

        private void AddLanguageIfNotExists(ApplicationLanguage language)
        {
            if (_context.Languages.IgnoreQueryFilters().Any(l => l.TenantId == language.TenantId && l.Name == language.Name))
            {
                return;
            }

            _context.Languages.Add(language);
            _context.SaveChanges();
        }
    }
}
