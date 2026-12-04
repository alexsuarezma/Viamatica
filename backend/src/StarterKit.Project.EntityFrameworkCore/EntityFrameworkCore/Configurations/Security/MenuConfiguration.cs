using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Security.Menus;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Security
{
    public class MenuConfiguration : IEntityTypeConfiguration<Menu>
    {
        public void Configure(EntityTypeBuilder<Menu> builder)
        {
            builder.ToTable("Menus");
            builder.Property(m => m.Name).IsRequired().HasMaxLength(Menu.MaxNameLength);
            builder.Property(m => m.Route).HasMaxLength(Menu.MaxRouteLength);
            builder.Property(m => m.Icon).HasMaxLength(Menu.MaxIconLength);
            builder.Property(m => m.PermissionName).HasMaxLength(Menu.MaxPermissionNameLength);

            builder.HasOne<Menu>().WithMany().HasForeignKey(m => m.ParentId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(m => new { m.ParentId, m.Order });
        }
    }
}
