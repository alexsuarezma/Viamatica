using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Abp.Runtime.Session;
using Abp.Timing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StarterKit.Project.App.Security.UserSessions.Dto;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Security.UserSessions
{
    [AbpAuthorize(PermissionNames.Pages_Security_UserSessions)]
    public class UserSessionAppService : ProjectAppServiceBase, IUserSessionAppService
    {
        private readonly IRepository<UserSession, Guid> _sessionRepository;
        private readonly IRepository<User, long> _userRepository;
        private readonly UserSessionManager _sessionManager;
        private readonly ILoggerFactory _loggerFactory;

        public IPrincipalAccessor PrincipalAccessor { get; set; }

        public UserSessionAppService(
            IRepository<UserSession, Guid> sessionRepository,
            IRepository<User, long> userRepository,
            UserSessionManager sessionManager,
            ILoggerFactory loggerFactory)
        {
            _sessionRepository = sessionRepository;
            _userRepository = userRepository;
            _sessionManager = sessionManager;
            _loggerFactory = loggerFactory;
        }

        public async Task<PagedResultDto<UserSessionDto>> GetAll(GetUserSessionsInput input)
        {
            var now = Clock.Now;
            var users = _userRepository.GetAll();

            var query =
                from s in _sessionRepository.GetAll()
                    .WhereIf(input.UserId.HasValue, x => x.UserId == input.UserId.Value)
                    .WhereIf(input.OnlyActive, x => x.LogoutTime == null && x.RevokedTime == null && x.ExpirationTime > now)
                join u in users on s.UserId equals u.Id
                join r in users on s.RevokedByUserId equals (long?)r.Id into revokers
                from r in revokers.DefaultIfEmpty()
                select new UserSessionDto
                {
                    Id = s.Id,
                    UserId = s.UserId,
                    UserName = u.UserName,
                    IssuedTime = s.LoginTime,
                    ExpirationTime = s.ExpirationTime,
                    LogoutTime = s.LogoutTime,
                    RevokedTime = s.RevokedTime,
                    RevokedByUserName = r.UserName,
                    ClientIpAddress = s.ClientIp,
                    IsActive = s.LogoutTime == null && s.RevokedTime == null && s.ExpirationTime > now
                };

            var totalCount = await query.CountAsync();

            var sorting = string.IsNullOrWhiteSpace(input.Sorting) ? "IssuedTime DESC" : input.Sorting;
            var items = await query
                .OrderBy(sorting)
                .PageBy(input)
                .ToListAsync();

            return new PagedResultDto<UserSessionDto>(totalCount, items);
        }

        [AbpAuthorize(PermissionNames.Pages_Security_UserSessions_ChangeStatus)]
        public async Task Revoke(EntityDto<Guid> input)
        {
            var currentJti = PrincipalAccessor?.Principal?.FindFirst(UserSessionConsts.JtiClaimType)?.Value;

            await _sessionManager.RevokeAsync(input.Id, AbpSession.UserId, currentJti);

            _loggerFactory.CreateLogger("Security").LogWarning(
                "Sesión {SessionId} revocada por {ActorId}", input.Id, AbpSession.UserId);
        }
    }
}
