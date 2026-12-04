using Abp.Application.Services.Dto;
using Abp.Auditing;
using Abp.AutoMapper;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.Sessions.Dto
{
    [AutoMapFrom(typeof(User))]
    public class UserLoginInfoDto : EntityDto<long>
    {
        public string Name { get; set; }

        public string Surname { get; set; }

        public string UserName { get; set; }

        [DisableAuditing]
        public string EmailAddress { get; set; }
    }
}
