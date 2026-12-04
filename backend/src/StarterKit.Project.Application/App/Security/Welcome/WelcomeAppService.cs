using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Authorization.Users;
using Abp.Domain.Repositories;
using Abp.Runtime.Session;
using Abp.Timing;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Security.UserSessions;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Security.Welcome.Dto;
using StarterKit.Project.App.Shared.Time;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Security.Welcome
{
    /// <summary>Pantalla de bienvenida (S-34, S-54): conteos de <c>fn_welcome_summary</c> y listas del Supervisor por LINQ.</summary>
    [AbpAuthorize]
    public class WelcomeAppService : ProjectAppServiceBase, IWelcomeAppService
    {
        private const int RecentRejectionDays = 7;

        private readonly IWelcomeQueries _welcomeQueries;
        private readonly IBusinessClock _businessClock;
        private readonly IRepository<User, long> _userRepository;
        private readonly IRepository<Role> _roleRepository;
        private readonly IRepository<UserRole, long> _userRoleRepository;
        private readonly IRepository<UserStatus, string> _statusRepository;
        private readonly IRepository<UserSession, Guid> _sessionRepository;

        public WelcomeAppService(
            IWelcomeQueries welcomeQueries,
            IBusinessClock businessClock,
            IRepository<User, long> userRepository,
            IRepository<Role> roleRepository,
            IRepository<UserRole, long> userRoleRepository,
            IRepository<UserStatus, string> statusRepository,
            IRepository<UserSession, Guid> sessionRepository)
        {
            _welcomeQueries = welcomeQueries;
            _businessClock = businessClock;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _userRoleRepository = userRoleRepository;
            _statusRepository = statusRepository;
            _sessionRepository = sessionRepository;
        }

        public async Task<WelcomeSummaryDto> GetSummary()
        {
            var userId = AbpSession.GetUserId();
            var today = _businessClock.Today;
            var user = await _userRepository.GetAsync(userId);
            var row = await _welcomeQueries.GetSummaryAsync(userId, today);
            var roleNames = await RoleNamesAsync(new[] { userId });

            var summary = new WelcomeSummaryDto
            {
                User = new WelcomeUserDto
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    Name = user.Name,
                    Surname = user.Surname,
                    FullName = user.FullName,
                    EmailAddress = user.EmailAddress,
                    RoleName = roleNames.GetValueOrDefault(userId),
                    StatusDescription = (await _statusRepository.FirstOrDefaultAsync(user.StatusId))?.Description,
                    LastLoginTime = await _sessionRepository.GetAll().Where(s => s.UserId == userId)
                        .OrderByDescending(s => s.LoginTime).Select(s => (DateTime?)s.LoginTime).Skip(1).FirstOrDefaultAsync(),
                    CreationTime = user.CreationTime
                },
                BusinessDate = today,
                Scope = row?.Scope ?? WelcomeScopes.None,
                AttendedTicketsToday = row?.AttendedTicketsToday ?? 0,
                PendingApprovalsCount = row?.PendingApprovalsCount ?? 0,
                AssignedDesk = row?.AssignedDeskId == null
                    ? null
                    : new AssignedDeskDto { DeskId = row.AssignedDeskId.Value, DeskName = row.AssignedDeskName }
            };

            if (summary.Scope == WelcomeScopes.Supervisor)
            {
                var since = Clock.Now.AddDays(-RecentRejectionDays);
                summary.PendingApprovals = await CreatedByAsync(userId, u => u.StatusId == UserStatusIds.PendingApproval);
                summary.RecentRejections = await CreatedByAsync(userId,
                    u => u.StatusId == UserStatusIds.Rejected && u.ApprovalTime >= since);
            }

            return summary;
        }

        private async Task<List<PendingUserDto>> CreatedByAsync(long creatorId, System.Linq.Expressions.Expression<Func<User, bool>> predicate)
        {
            var users = await _userRepository.GetAll().Where(u => u.CreatorUserId == creatorId).Where(predicate)
                .OrderByDescending(u => u.CreationTime).Take(50).ToListAsync();
            var roles = await RoleNamesAsync(users.Select(u => u.Id).ToList());
            return users.Select(u => new PendingUserDto
            {
                Id = u.Id,
                UserName = u.UserName,
                FullName = u.FullName,
                RoleName = roles.GetValueOrDefault(u.Id),
                StatusId = u.StatusId,
                CreationTime = u.CreationTime,
                RejectionReason = u.RejectionReason
            }).ToList();
        }

        private async Task<Dictionary<long, string>> RoleNamesAsync(IReadOnlyCollection<long> userIds)
        {
            var rows = await (from ur in _userRoleRepository.GetAll()
                              join r in _roleRepository.GetAll() on ur.RoleId equals r.Id
                              where userIds.Contains(ur.UserId)
                              select new { ur.UserId, r.Name }).ToListAsync();
            return rows.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.First().Name);
        }
    }
}
