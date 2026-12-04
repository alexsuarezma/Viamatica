using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Security.UserStatuses;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Security
{
    public class UserStatusConfiguration : IEntityTypeConfiguration<UserStatus>
    {
        public void Configure(EntityTypeBuilder<UserStatus> builder)
        {
            builder.ConfigureCodeCatalog("UserStatuses", UserStatus.MaxDescriptionLengthValue);
        }
    }
}
