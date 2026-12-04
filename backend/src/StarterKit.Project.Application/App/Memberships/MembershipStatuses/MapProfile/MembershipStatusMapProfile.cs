using AutoMapper;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Memberships.MembershipStatuses.MapProfile
{
    public class MembershipStatusMapProfile : Profile
    {
        public MembershipStatusMapProfile()
        {
            CreateMap<MembershipStatus, CatalogDto<string>>().ForMember(d => d.IsActive, o => o.MapFrom(_ => true));
        }
    }
}