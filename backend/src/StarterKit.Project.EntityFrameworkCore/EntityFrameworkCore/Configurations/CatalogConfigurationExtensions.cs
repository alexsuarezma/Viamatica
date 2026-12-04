using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.EntityFrameworkCore.Configurations
{
    public static class CatalogConfigurationExtensions
    {
        /// <summary>Catálogo con código de 3 letras como PK (S-04): <c>varchar(3)</c> con check <c>^[A-Z]{3}$</c>.</summary>
        public static void ConfigureCodeCatalog<T>(this EntityTypeBuilder<T> builder, string table, int maxDescriptionLength)
            where T : CatalogEntity<string>
        {
            builder.ToTable(table, t => t.HasCheckConstraint($"CK_{table}_Id", $"\"Id\" ~ '{CatalogConsts.CodeRegex}'"));
            builder.Property(c => c.Id).HasMaxLength(CatalogConsts.CodeLength).ValueGeneratedNever();
            builder.ConfigureCatalogColumns<T, string>(maxDescriptionLength);
        }

        /// <summary>Descripción e <c>IsSystem</c> (S-50).</summary>
        public static void ConfigureCatalogColumns<T, TKey>(this EntityTypeBuilder<T> builder, int maxDescriptionLength)
            where T : CatalogEntity<TKey>
        {
            builder.Property(c => c.Description).IsRequired().HasMaxLength(maxDescriptionLength);
            builder.Property(c => c.IsSystem).IsRequired();
        }
    }
}
