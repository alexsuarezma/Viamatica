using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Memberships.Payments;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Memberships
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("Payments", t => t.HasCheckConstraint("CK_Payments_Amount", "\"Amount\" > 0"));
            builder.Property(p => p.Amount).HasPrecision(MoneyRules.Precision, MoneyRules.Scale);

            builder.HasOne<Member>().WithMany().HasForeignKey(p => p.MemberId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Membership>().WithMany().HasForeignKey(p => p.MembershipId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<PaymentMethod>().WithMany().HasForeignKey(p => p.PaymentMethodId).OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(p => p.MemberId);
            builder.HasIndex(p => p.MembershipId);
        }
    }
}
