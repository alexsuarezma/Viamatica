using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Memberships
{
    public class PlanConfiguration : IEntityTypeConfiguration<Plan>
    {
        public void Configure(EntityTypeBuilder<Plan> builder)
        {
            builder.ToTable("Plans", t =>
            {
                t.HasCheckConstraint("CK_Plans_DurationMonths", $"\"DurationMonths\" BETWEEN {Plan.MinDurationMonths} AND {Plan.MaxDurationMonths}");
                t.HasCheckConstraint("CK_Plans_Price", "\"Price\" > 0");
            });
            builder.Property(p => p.Name).IsRequired().HasMaxLength(Plan.MaxNameLength);
            builder.Property(p => p.Description).HasMaxLength(Plan.MaxDescriptionLength);
            builder.Property(p => p.Price).HasPrecision(MoneyRules.Precision, MoneyRules.Scale);

            builder.HasMany(p => p.Benefits)
                .WithOne()
                .HasForeignKey(b => b.PlanId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(p => p.Benefits).UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasIndex(p => p.Name).IsUnique().HasFilter("NOT \"IsDeleted\"");
        }
    }
}
