using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Memberships.PaymentMethods;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Memberships
{
    /// <summary><c>methodpayment</c>. Id entero con identidad: la semilla inserta 1–5 y luego ajusta la secuencia (F2-04).</summary>
    public class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
    {
        public void Configure(EntityTypeBuilder<PaymentMethod> builder)
        {
            builder.ToTable("PaymentMethods");
            builder.ConfigureCatalogColumns<PaymentMethod, int>(PaymentMethod.MaxDescriptionLengthValue);
            builder.Property(m => m.IsActive).IsRequired();
        }
    }
}
