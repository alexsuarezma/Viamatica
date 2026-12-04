using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Memberships.Plans;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Memberships
{
    /// <summary>Hijo de <c>Plan</c>: la FK requerida se configura en <see cref="PlanConfiguration"/>.</summary>
    public class BenefitConfiguration : IEntityTypeConfiguration<Benefit>
    {
        public void Configure(EntityTypeBuilder<Benefit> builder)
        {
            builder.ToTable("Benefits");
            builder.Property(b => b.Name).IsRequired().HasMaxLength(Benefit.MaxNameLength);
        }
    }
}
