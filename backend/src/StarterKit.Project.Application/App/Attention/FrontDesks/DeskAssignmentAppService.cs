using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Authorization.Users;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.FrontDesks.Dto;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Attention.FrontDesks
{
    /// <summary>Asignación de asesores a puntos (tabla <c>userdesk</c>), sólo Supervisor. Reglas en <see cref="FrontDeskManager"/>.</summary>
    [AbpAuthorize(PermissionNames.Pages_Attention_DeskAssignments)]
    public class DeskAssignmentAppService : ProjectAppServiceBase, IDeskAssignmentAppService
    {
        private readonly IRepository<FrontDesk> _deskRepository;
        private readonly IRepository<UserDesk> _userDeskRepository;
        private readonly IRepository<DeskSession> _sessionRepository;
        private readonly IRepository<User, long> _userRepository;
        private readonly IRepository<Role> _roleRepository;
        private readonly IRepository<UserRole, long> _userRoleRepository;
        private readonly FrontDeskManager _manager;

        public DeskAssignmentAppService(
            IRepository<FrontDesk> deskRepository,
            IRepository<UserDesk> userDeskRepository,
            IRepository<DeskSession> sessionRepository,
            IRepository<User, long> userRepository,
            IRepository<Role> roleRepository,
            IRepository<UserRole, long> userRoleRepository,
            FrontDeskManager manager)
        {
            _deskRepository = deskRepository;
            _userDeskRepository = userDeskRepository;
            _sessionRepository = sessionRepository;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _userRoleRepository = userRoleRepository;
            _manager = manager;
        }

        public async Task<ListResultDto<DeskBoardItemDto>> GetDeskBoard()
        {
            var desks = await _deskRepository.GetAll().OrderBy(d => d.Name).ToListAsync();
            var assignments = await (from ud in _userDeskRepository.GetAll()
                                     join u in _userRepository.GetAll() on ud.UserId equals u.Id
                                     select new { ud.DeskId, u.Id, u.UserName, u.Name, u.Surname, u.StatusId }).ToListAsync();
            var sessions = await (from s in _sessionRepository.GetAll().Where(s => s.EndTime == null)
                                  join u in _userRepository.GetAll() on s.UserId equals u.Id
                                  select new { s.Id, s.DeskId, s.UserId, u.UserName, s.StartTime, s.LastHeartbeatTime }).ToListAsync();

            var board = desks.Select(d =>
            {
                var open = sessions.FirstOrDefault(s => s.DeskId == d.Id);
                return new DeskBoardItemDto
                {
                    DeskId = d.Id,
                    DeskName = d.Name,
                    IsActive = d.IsActive,
                    Advisors = assignments.Where(a => a.DeskId == d.Id).Select(a => new DeskAdvisorDto
                    {
                        UserId = a.Id,
                        UserName = a.UserName,
                        FullName = a.Name + " " + a.Surname,
                        StatusId = a.StatusId,
                        HasOpenSession = open?.UserId == a.Id
                    }).ToList(),
                    OpenSession = open == null
                        ? null
                        : new OpenDeskSessionDto
                        {
                            DeskSessionId = open.Id,
                            UserId = open.UserId,
                            UserName = open.UserName,
                            StartTime = open.StartTime,
                            LastHeartbeatTime = open.LastHeartbeatTime
                        }
                };
            }).ToList();

            return new ListResultDto<DeskBoardItemDto>(board);
        }

        public async Task<PagedResultDto<DeskAssignmentDto>> GetAll(GetDeskAssignmentsInput input)
        {
            var query = Project(_userDeskRepository.GetAll()
                .WhereIf(input.DeskId.HasValue, ud => ud.DeskId == input.DeskId)
                .WhereIf(input.UserId.HasValue, ud => ud.UserId == input.UserId));
            var total = await query.CountAsync();
            var items = await query.OrderBy(a => a.DeskName).ThenBy(a => a.UserName).PageBy(input).ToListAsync();
            return new PagedResultDto<DeskAssignmentDto>(total, items);
        }

        /// <summary>Asesores ACT sin punto asignado (S-22).</summary>
        public async Task<ListResultDto<AdvisorLookupDto>> GetAssignableAdvisors()
        {
            var advisorRoleIds = _roleRepository.GetAll().Where(r => r.Name == StaticRoleNames.Tenants.Advisor).Select(r => r.Id);
            var advisorIds = _userRoleRepository.GetAll().Where(ur => advisorRoleIds.Contains(ur.RoleId)).Select(ur => ur.UserId);
            var assigned = _userDeskRepository.GetAll().Select(ud => ud.UserId);

            var advisors = await _userRepository.GetAll()
                .Where(u => advisorIds.Contains(u.Id) && !assigned.Contains(u.Id) && u.StatusId == UserStatusIds.Active)
                .OrderBy(u => u.UserName)
                .Select(u => new AdvisorLookupDto { UserId = u.Id, UserName = u.UserName, FullName = u.Name + " " + u.Surname })
                .ToListAsync();
            return new ListResultDto<AdvisorLookupDto>(advisors);
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_DeskAssignments_Create)]
        public async Task<DeskAssignmentDto> Assign(AssignAdvisorInput input)
        {
            var assignment = await _manager.AssignAdvisorAsync(input.DeskId, input.UserId);
            return await Project(_userDeskRepository.GetAll().Where(ud => ud.Id == assignment.Id)).SingleAsync();
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_DeskAssignments_Delete)]
        public async Task Unassign(AssignAdvisorInput input)
        {
            await _manager.UnassignAdvisorAsync(input.DeskId, input.UserId);
        }

        private IQueryable<DeskAssignmentDto> Project(IQueryable<UserDesk> assignments) =>
            from ud in assignments
            join d in _deskRepository.GetAll() on ud.DeskId equals d.Id
            join u in _userRepository.GetAll() on ud.UserId equals u.Id
            join c in _userRepository.GetAll() on ud.CreatorUserId equals (long?)c.Id into creators
            from c in creators.DefaultIfEmpty()
            select new DeskAssignmentDto
            {
                Id = ud.Id,
                DeskId = d.Id,
                DeskName = d.Name,
                UserId = u.Id,
                UserName = u.UserName,
                FullName = u.Name + " " + u.Surname,
                CreationTime = ud.CreationTime,
                CreatorUserName = c.UserName
            };
    }
}
