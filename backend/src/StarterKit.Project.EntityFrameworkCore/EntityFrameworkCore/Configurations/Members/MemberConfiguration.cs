using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.App.Shared.Security;
using StarterKit.Project.EntityFrameworkCore.Encryption;
using StarterKit.Project.EntityFrameworkCore.ValueConverters;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Members
{
    public class MemberConfiguration : IEntityTypeConfiguration<Member>
    {
        private const string PhoneCheck = "~ '^09[0-9]{8}$'";

        public void Configure(EntityTypeBuilder<Member> builder)
        {
            builder.ToTable("Members", t =>
            {
                t.HasCheckConstraint("CK_Members_Address", $"char_length(btrim(\"Address\")) BETWEEN {Member.MinAddressLength} AND {Member.MaxAddressLength}");
                t.HasCheckConstraint("CK_Members_Phone", $"\"Phone\" {PhoneCheck}");
                t.HasCheckConstraint("CK_Members_EmergencyContactPhone", $"\"EmergencyContactPhone\" {PhoneCheck}");
                t.HasCheckConstraint("CK_Members_EmergencyPhoneDiffers", "\"Phone\" <> \"EmergencyContactPhone\"");
            });

            builder.Property(m => m.FirstName).IsRequired().HasMaxLength(Member.MaxFirstNameLength);
            builder.Property(m => m.LastName).IsRequired().HasMaxLength(Member.MaxLastNameLength);
            builder.Property(m => m.Address).IsRequired().HasMaxLength(Member.MaxAddressLength);

            // Datos sensibles cifrados (S-39, ADR-002): sólo igualdad.
            builder.Property(m => m.Identification)
                .IsRequired()
                .HasConversion(DomainValueConverters.EncryptedIdentification())
                .HasMaxLength(FieldEncryptionConsts.ColumnLength);
            builder.Property(m => m.Email).IsRequired().IsEncrypted();

            builder.Property(m => m.Phone)
                .IsRequired()
                .HasConversion(DomainValueConverters.MobilePhone)
                .HasMaxLength(MobilePhone.Length);

            // Owned type (mismas columnas en Members). No se usa ComplexProperty porque EF 8 InMemory no lo consulta.
            builder.OwnsOne(m => m.EmergencyContact, contact =>
            {
                contact.Property(c => c.Name)
                    .HasColumnName("EmergencyContactName")
                    .IsRequired()
                    .HasMaxLength(EmergencyContact.MaxNameLength);
                contact.Property(c => c.Phone)
                    .HasColumnName("EmergencyContactPhone")
                    .IsRequired()
                    .HasConversion(DomainValueConverters.MobilePhone)
                    .HasMaxLength(MobilePhone.Length);
            });
            builder.Navigation(m => m.EmergencyContact).IsRequired();

            // Un socio se registra una sola vez (S-36): único SIN filtro de borrado; se restaura en vez de duplicar.
            builder.HasIndex(m => m.Identification).IsUnique();
        }
    }
}
