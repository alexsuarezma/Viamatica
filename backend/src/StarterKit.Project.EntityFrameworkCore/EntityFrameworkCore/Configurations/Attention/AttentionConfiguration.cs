using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Attention.AttentionStatuses;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.Authorization.Users;
using AttentionEntity = StarterKit.Project.App.Attention.Tickets.Attention;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Attention
{
    /// <summary><c>attention</c>, hijo de <c>Ticket</c> (la FK requerida se configura en <see cref="TicketConfiguration"/>).</summary>
    public class AttentionConfiguration : IEntityTypeConfiguration<AttentionEntity>
    {
        public void Configure(EntityTypeBuilder<AttentionEntity> builder)
        {
            builder.ToTable("Attentions");
            builder.Property(a => a.AttentionTypeId).IsRequired().HasMaxLength(CatalogConsts.CodeLength);
            builder.Property(a => a.AnnulmentReason).HasMaxLength(AttentionEntity.MaxAnnulmentReasonLength);
            builder.Ignore(a => a.IsPending);
            builder.Ignore(a => a.IsInProgress);
            builder.Ignore(a => a.IsFinished);
            builder.Ignore(a => a.IsAnnulled);

            builder.HasOne<Member>().WithMany().HasForeignKey(a => a.MemberId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<AttentionType>().WithMany().HasForeignKey(a => a.AttentionTypeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<AttentionStatus>().WithMany().HasForeignKey(a => a.StatusId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<User>().WithMany().HasForeignKey(a => a.AdvisorUserId).OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(a => a.MemberId);
            builder.HasIndex(a => new { a.AdvisorUserId, a.StatusId });

            // Un asesor con una sola atención en curso: respaldo ante dos peticiones simultáneas (doble clic).
            builder.HasIndex(a => a.AdvisorUserId)
                .IsUnique()
                .HasFilter($"\"StatusId\" = {AttentionStatusIds.InProgress} AND NOT \"IsDeleted\"")
                .HasDatabaseName("IX_Attentions_AdvisorUserId_InProgress");
        }
    }
}
