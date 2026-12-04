using System;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Security.UserSessions.Dto;

namespace StarterKit.Project.App.Security.UserSessions
{
    public interface IUserSessionAppService : IApplicationService
    {
        Task<PagedResultDto<UserSessionDto>> GetAll(GetUserSessionsInput input);

        Task Revoke(EntityDto<Guid> input);
    }
}
