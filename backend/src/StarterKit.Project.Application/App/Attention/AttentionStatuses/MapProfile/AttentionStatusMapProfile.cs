using AutoMapper;
using StarterKit.Project.App.Attention.AttentionStatuses.Dto;

namespace StarterKit.Project.App.Attention.AttentionStatuses.MapProfile
{
    public class AttentionStatusMapProfile : Profile
    {
        public AttentionStatusMapProfile()
        {
            CreateMap<AttentionStatus, AttentionStatusDto>().ForMember(d => d.IsActive, o => o.MapFrom(_ => true));
        }
    }
}