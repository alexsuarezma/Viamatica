using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Attention
{
    public class DeskSessionConfiguration : IEntityTypeConfiguration<DeskSession>
    {
        private const string Open = "\"EndTime\" IS NULL";

        public void Configure(EntityTypeBuilder<DeskSession> builder)
        {
            builder.ToTable("DeskSessions", t => t.HasCheckConstraint(
                "CK_DeskSessions_EndReason",
                $"\"EndReason\" IS NULL OR \"EndReason\" IN ('{DeskSessionEndReasons.Closed}', '{DeskSessionEndReasons.Logout}', " +
                $"'{DeskSessionEndReasons.Abandoned}', '{DeskSessionEndReasons.Forced}')"));
            builder.Property(s => s.EndReason).HasMaxLength(DeskSessionEndReasons.Length);
            builder.Ignore(s => s.IsOpen);

            builder.HasOne<FrontDesk>().WithMany().HasForeignKey(s => s.DeskId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<User>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);

            // Exclusividad (ADR-006): un punto y un usuario con, a lo sumo, una sesión abierta.
            builder.HasIndex(s => s.DeskId).IsUnique().HasFilter(Open).HasDatabaseName("IX_DeskSessions_DeskId_Open");
            builder.HasIndex(s => s.UserId).IsUnique().HasFilter(Open).HasDatabaseName("IX_DeskSessions_UserId_Open");
            builder.HasIndex(s => s.LastHeartbeatTime).HasFilter(Open).HasDatabaseName("IX_DeskSessions_LastHeartbeatTime_Open");
        }
    }
}
