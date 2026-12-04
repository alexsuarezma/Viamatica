using AutoMapper;
using StarterKit.Project.App.Security.Users.Dto;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Security.Users.MapProfile
{
    public class UserAdministrationMapProfile : Profile
    {
        public UserAdministrationMapProfile()
        {
            // Rol, descripción de estado, creador, aprobador y sesión los completa el AppService en lote.
            CreateMap<User, UserListDto>()
                .ForMember(d => d.FullName, o => o.MapFrom(u => u.Name + " " + u.Surname))
                .ForMember(d => d.RoleName, o => o.Ignore())
                .ForMember(d => d.StatusDescription, o => o.Ignore())
                .ForMember(d => d.IsLockedOut, o => o.Ignore())
                .ForMember(d => d.HasActiveSession, o => o.Ignore())
                .ForMember(d => d.CreatorUserName, o => o.Ignore())
                .ForMember(d => d.ApproverUserName, o => o.Ignore())
                .ForMember(d => d.LastLoginTime, o => o.Ignore());
        }
    }
}
