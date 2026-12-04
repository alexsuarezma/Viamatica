using AutoMapper;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.Users.Dto
{
    public class UserMapProfile : Profile
    {
        public UserMapProfile()
        {
            // IsActive se deriva de StatusId (User.ChangeStatus/Approve/Reject): no se copia desde el DTO.
            CreateMap<UserDto, User>()
                .ForMember(x => x.Roles, opt => opt.Ignore())
                .ForMember(x => x.CreationTime, opt => opt.Ignore())
                .ForMember(x => x.IsActive, opt => opt.Ignore());

            CreateMap<CreateUserDto, User>()
                .ForMember(x => x.Roles, opt => opt.Ignore())
                .ForMember(x => x.IsActive, opt => opt.Ignore());
        }
    }
}
