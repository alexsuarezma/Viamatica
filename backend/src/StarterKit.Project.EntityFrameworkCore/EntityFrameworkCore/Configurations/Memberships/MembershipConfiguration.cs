using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Memberships
{
    public class MembershipConfiguration : IEntityTypeConfiguration<Membership>
    {
        public void Configure(EntityTypeBuilder<Membership> builder)
        {
            builder.ToTable("Memberships", t => t.HasCheckConstraint("CK_Memberships_Dates", "\"EndDate\" >= \"StartDate\""));
            builder.Property(m => m.StatusId).IsRequired().HasMaxLength(CatalogConsts.CodeLength);
            builder.Property(m => m.CancellationReason).HasMaxLength(Membership.MaxCancellationReasonLength);
            builder.Ignore(m => m.HasCurrentStatus);

            builder.HasOne<Plan>().WithMany().HasForeignKey(m => m.PlanId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<MembershipStatus>().WithMany().HasForeignKey(m => m.StatusId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Member>().WithMany().HasForeignKey(m => m.MemberId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<PaymentMethod>().WithMany().HasForeignKey(m => m.PaymentMethodId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Membership>().WithMany().HasForeignKey(m => m.PreviousMembershipId).OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(m => m.PaymentMethodChanges)
                .WithOne()
                .HasForeignKey(c => c.MembershipId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(m => m.PaymentMethodChanges).UsePropertyAccessMode(PropertyAccessMode.Field);

            // Una sola membresía vigente por socio (S-41).
            builder.HasIndex(m => m.MemberId)
                .IsUnique()
                .HasFilter($"\"StatusId\" IN ('{MembershipStatusIds.Active}', '{MembershipStatusIds.PlanChange}') AND NOT \"IsDeleted\"")
                .HasDatabaseName("IX_Memberships_MemberId_Current");
            builder.HasIndex(m => new { m.MemberId, m.StartDate });
            builder.HasIndex(m => m.PlanId);
        }
    }
}
