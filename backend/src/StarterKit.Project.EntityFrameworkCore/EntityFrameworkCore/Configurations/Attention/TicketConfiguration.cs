using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Attention
{
    public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
    {
        public void Configure(EntityTypeBuilder<Ticket> builder)
        {
            builder.ToTable("Tickets", t => t.HasCheckConstraint("CK_Tickets_Code", $"\"Code\" ~ '{TicketCode.Regex}'"));
            builder.Property(t => t.Code).IsRequired().HasMaxLength(TicketCode.Length);
            builder.Property(t => t.AttentionTypeId).IsRequired().HasMaxLength(CatalogConsts.CodeLength);
            builder.Ignore(t => t.IsPending);

            builder.HasOne<AttentionType>().WithMany().HasForeignKey(t => t.AttentionTypeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<FrontDesk>().WithMany().HasForeignKey(t => t.DeskId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<User>().WithMany().HasForeignKey(t => t.SupervisorUserId).OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(t => t.Attentions)
                .WithOne()
                .HasForeignKey(a => a.TicketId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            builder.Navigation(t => t.Attentions).UsePropertyAccessMode(PropertyAccessMode.Field);

            // El código se reinicia cada día (S-30): único por fecha de negocio, también entre anulados.
            builder.HasIndex(t => new { t.BusinessDate, t.Code }).IsUnique();
            builder.HasIndex(t => new { t.BusinessDate, t.DeskId });
            builder.HasIndex(t => new { t.BusinessDate, t.SupervisorUserId });
        }
    }
}
