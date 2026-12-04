using System;
using Abp.Application.Services.Dto;

namespace StarterKit.Project.App.Security.UserSessions.Dto
{
    public class UserSessionDto : EntityDto<Guid>
    {
        public long UserId { get; set; }

        public string UserName { get; set; }

        public DateTime IssuedTime { get; set; }

        public DateTime ExpirationTime { get; set; }

        public DateTime? LogoutTime { get; set; }

        public DateTime? RevokedTime { get; set; }

        public string RevokedByUserName { get; set; }

        public string ClientIpAddress { get; set; }

        public bool IsActive { get; set; }
    }
}
