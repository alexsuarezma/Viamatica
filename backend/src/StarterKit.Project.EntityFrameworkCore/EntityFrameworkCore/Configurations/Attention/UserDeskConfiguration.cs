using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Attention
{
    /// <summary>
    /// <c>userdesk</c>: PK surrogada en vez de la compuesta del enunciado, para poder reasignar después de un borrado lógico.
    /// La FK a <c>FrontDesks</c> (requerida) se configura en <see cref="FrontDeskConfiguration"/>.
    /// </summary>
    public class UserDeskConfiguration : IEntityTypeConfiguration<UserDesk>
    {
        public void Configure(EntityTypeBuilder<UserDesk> builder)
        {
            builder.ToTable("UserDesks");
            builder.HasOne<User>().WithMany().HasForeignKey(ud => ud.UserId).OnDelete(DeleteBehavior.Restrict);

            // Un punto por asesor (S-22) y una sola asignación vigente por par.
            builder.HasIndex(ud => ud.UserId).IsUnique().HasFilter("NOT \"IsDeleted\"");
            builder.HasIndex(ud => new { ud.DeskId, ud.UserId }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        }
    }
}
