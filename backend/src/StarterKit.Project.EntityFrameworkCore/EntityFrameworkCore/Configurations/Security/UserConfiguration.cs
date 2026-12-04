using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Security
{
    /// <summary>
    /// Columnas nuevas de <c>Users</c> (tabla <c>user</c> del enunciado). El cifrado de <c>Identification</c> y del correo
    /// está en <c>ProjectDbContext.OnModelCreating</c>, junto al resto de columnas cifradas de ABP.
    /// </summary>
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.Property(u => u.StatusId)
                .IsRequired()
                .HasMaxLength(CatalogConsts.CodeLength)
                .HasDefaultValue(UserStatusIds.Active);
            builder.Property(u => u.RejectionReason).HasMaxLength(User.MaxRejectionReasonLength);

            builder.HasOne<UserStatus>().WithMany().HasForeignKey(u => u.StatusId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<User>().WithMany().HasForeignKey(u => u.ApproverUserId).OnDelete(DeleteBehavior.Restrict);

            // Únicos SIN filtro de borrado (S-13): un nombre, correo o identificación eliminado no se reutiliza.
            // Por tenant (amplía los índices de ABP): los usuarios del host (TenantId NULL) no chocan entre sí en PostgreSQL.
            builder.HasIndex(u => new { u.TenantId, u.NormalizedUserName }).IsUnique();
            builder.HasIndex(u => new { u.TenantId, u.NormalizedEmailAddress }).IsUnique();
            builder.HasIndex(u => new { u.TenantId, u.Identification }).IsUnique();
        }
    }
}
