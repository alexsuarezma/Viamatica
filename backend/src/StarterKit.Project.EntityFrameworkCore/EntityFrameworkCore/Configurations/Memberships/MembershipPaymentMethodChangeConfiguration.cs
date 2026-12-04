using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Memberships.Memberships;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Memberships
{
    /// <summary>Historial "quién y cuándo" (S-45). Hijo de <c>Membership</c>: la FK requerida está en <see cref="MembershipConfiguration"/>.</summary>
    public class MembershipPaymentMethodChangeConfiguration : IEntityTypeConfiguration<MembershipPaymentMethodChange>
    {
        public void Configure(EntityTypeBuilder<MembershipPaymentMethodChange> builder)
        {
            builder.ToTable("MembershipPaymentMethodChanges", t => t.HasCheckConstraint(
                "CK_MembershipPaymentMethodChanges_Differs", "\"PreviousPaymentMethodId\" <> \"NewPaymentMethodId\""));

            builder.HasOne<PaymentMethod>().WithMany().HasForeignKey(c => c.PreviousPaymentMethodId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<PaymentMethod>().WithMany().HasForeignKey(c => c.NewPaymentMethodId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<User>().WithMany().HasForeignKey(c => c.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
