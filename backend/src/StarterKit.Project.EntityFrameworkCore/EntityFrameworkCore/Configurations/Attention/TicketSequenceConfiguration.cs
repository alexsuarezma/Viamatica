using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Attention
{
    /// <summary>Contador diario por tipo. Sólo lo escribe <c>fn_ticket_next_code</c> (ADR-005).</summary>
    public class TicketSequenceConfiguration : IEntityTypeConfiguration<TicketSequence>
    {
        public void Configure(EntityTypeBuilder<TicketSequence> builder)
        {
            builder.ToTable("TicketSequences", t => t.HasCheckConstraint(
                "CK_TicketSequences_LastNumber", $"\"LastNumber\" BETWEEN 1 AND {TicketCode.MaxNumber}"));
            builder.HasKey(s => new { s.AttentionTypeId, s.BusinessDate });
            builder.Property(s => s.AttentionTypeId).HasMaxLength(CatalogConsts.CodeLength);
            builder.HasOne<AttentionType>().WithMany().HasForeignKey(s => s.AttentionTypeId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
