using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Attention.FrontDesks;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Attention
{
    public class FrontDeskConfiguration : IEntityTypeConfiguration<FrontDesk>
    {
        /// <summary>Propiedad sombra mapeada a la columna de sistema <c>xmin</c> de PostgreSQL (ADR-006).</summary>
        public const string RowVersion = "xmin";

        public void Configure(EntityTypeBuilder<FrontDesk> builder)
        {
            builder.ToTable("FrontDesks");
            builder.Property(d => d.Name).IsRequired().HasMaxLength(FrontDesk.MaxNameLength);
            builder.Property(d => d.IsActive).IsRequired();

            // Concurrencia optimista: cada asignación toca la raíz (LastAssignmentTime), así dos asignaciones
            // simultáneas al mismo punto no pueden superar el máximo de asesores.
            builder.Property<uint>(RowVersion).IsRowVersion();

            builder.HasMany(d => d.UserDesks)
                .WithOne()
                .HasForeignKey(ud => ud.DeskId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(d => d.UserDesks).UsePropertyAccessMode(PropertyAccessMode.Field);

            builder.HasIndex(d => d.Name).IsUnique().HasFilter("NOT \"IsDeleted\"");
        }
    }
}
