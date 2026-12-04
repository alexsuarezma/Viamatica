using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StarterKit.Project.App.Attention.AttentionTypes;

namespace StarterKit.Project.EntityFrameworkCore.Configurations.Attention
{
    public class AttentionTypeConfiguration : IEntityTypeConfiguration<AttentionType>
    {
        public void Configure(EntityTypeBuilder<AttentionType> builder)
        {
            builder.ConfigureCodeCatalog("AttentionTypes", AttentionType.MaxDescriptionLengthValue);
        }
    }
}
