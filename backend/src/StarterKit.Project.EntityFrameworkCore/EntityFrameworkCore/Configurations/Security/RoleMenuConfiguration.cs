using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Security.Menus;
using StarterKit.Project.Authorization.Roles;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Security
{
    public class RoleMenuConfiguration : IEntityTypeConfiguration<RoleMenu>
    {
        public void Configure(EntityTypeBuilder<RoleMenu> builder)
        {
            builder.ToTable("RoleMenus");
            builder.HasOne<Role>().WithMany().HasForeignKey(rm => rm.RoleId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Menu>().WithMany().HasForeignKey(rm => rm.MenuId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(rm => new { rm.RoleId, rm.MenuId }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        }
    }
}
