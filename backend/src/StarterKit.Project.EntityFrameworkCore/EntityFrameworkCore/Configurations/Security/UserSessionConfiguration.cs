using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Security
{
    public class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
    {
        public void Configure(EntityTypeBuilder<UserSession> builder)
        {
            builder.ToTable("UserSessions");
            builder.HasKey(s => s.Id);

            builder.Property(s => s.UserId).IsRequired();
            builder.Property(s => s.Jti).IsRequired().HasMaxLength(UserSessionConsts.MaxJtiLength);
            builder.Property(s => s.LoginTime).IsRequired();
            builder.Property(s => s.ExpirationTime).IsRequired();
            builder.Property(s => s.ClientIp).HasMaxLength(UserSessionConsts.MaxClientIpLength);
            builder.Property(s => s.UserAgent).HasMaxLength(UserSessionConsts.MaxUserAgentLength);

            builder.HasIndex(s => s.Jti).IsUnique();

            // Sesiones activas por usuario (indicador de sesión activa / revocación).
            builder.HasIndex(s => s.UserId)
                .HasDatabaseName("IX_UserSessions_UserId_Active")
                .HasFilter("\"LogoutTime\" IS NULL AND \"RevokedTime\" IS NULL");

            builder.HasOne<User>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<User>().WithMany().HasForeignKey(s => s.RevokedByUserId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
