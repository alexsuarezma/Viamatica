using AutoMapper;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Security.UserStatuses.MapProfile
{
    public class UserStatusMapProfile : Profile
    {
        public UserStatusMapProfile()
        {
            CreateMap<UserStatus, CatalogDto<string>>().ForMember(d => d.IsActive, o => o.MapFrom(_ => true));
        }
    }
}