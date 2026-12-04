using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Attention.AttentionStatuses;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Attention
{
    /// <summary>Id entero con identidad: la semilla inserta 1–4 y luego ajusta la secuencia (F2-04).</summary>
    public class AttentionStatusConfiguration : IEntityTypeConfiguration<AttentionStatus>
    {
        public void Configure(EntityTypeBuilder<AttentionStatus> builder)
        {
            builder.ToTable("AttentionStatuses", t => t.HasCheckConstraint("CK_AttentionStatuses_Code", $"\"Code\" ~ '{CatalogConsts.CodeRegex}'"));
            builder.Property(s => s.Code).IsRequired().HasMaxLength(CatalogConsts.CodeLength);
            builder.ConfigureCatalogColumns<AttentionStatus, int>(AttentionStatus.MaxDescriptionLengthValue);
            builder.HasIndex(s => s.Code).IsUnique();
        }
    }
}
