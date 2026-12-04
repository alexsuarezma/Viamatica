using AutoMapper;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Attention.AttentionTypes.MapProfile
{
    public class AttentionTypeMapProfile : Profile
    {
        public AttentionTypeMapProfile()
        {
            CreateMap<AttentionType, CatalogDto<string>>().ForMember(d => d.IsActive, o => o.MapFrom(_ => true));
        }
    }
}