using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Memberships.MembershipStatuses;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Memberships
{
    public class MembershipStatusConfiguration : IEntityTypeConfiguration<MembershipStatus>
    {
        public void Configure(EntityTypeBuilder<MembershipStatus> builder)
        {
            builder.ConfigureCodeCatalog("MembershipStatuses", MembershipStatus.MaxDescriptionLengthValue);
        }
    }
}
