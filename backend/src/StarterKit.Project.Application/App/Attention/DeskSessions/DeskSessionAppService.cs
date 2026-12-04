using System;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Runtime.Session;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Attention.DeskSessions.Dto;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Attention.DeskSessions
{
    /// <summary>Sesión de punto del asesor (ADR-006, S-26): abre en su punto asignado, heartbeat cada 60 s y cierre.</summary>
    [AbpAuthorize(PermissionNames.Pages_Attention_DeskSessions)]
    public class DeskSessionAppService : ProjectAppServiceBase, IDeskSessionAppService
    {
        private readonly IRepository<DeskSession> _sessionRepository;
        private readonly IRepository<UserDesk> _userDeskRepository;
        private readonly IRepository<FrontDesk> _deskRepository;
        private readonly IRepository<User, long> _userRepository;
        private readonly DeskSessionManager _manager;

        public DeskSessionAppService(
            IRepository<DeskSession> sessionRepository,
            IRepository<UserDesk> userDeskRepository,
            IRepository<FrontDesk> deskRepository,
            IRepository<User, long> userRepository,
            DeskSessionManager manager)
        {
            _sessionRepository = sessionRepository;
            _userDeskRepository = userDeskRepository;
            _deskRepository = deskRepository;
            _userRepository = userRepository;
            _manager = manager;
        }

        public async Task<DeskSessionDto> GetMyCurrent()
        {
            var userId = AbpSession.GetUserId();
            return await Project(_sessionRepository.GetAll().Where(s => s.UserId == userId && s.EndTime == null)).FirstOrDefaultAsync();
        }

        /// <summary>Abre la sesión en el punto asignado al asesor. Lanza <c>AdvisorNotAssignedToDesk</c> si no tiene punto.</summary>
        public async Task<DeskSessionDto> Open()
        {
            var userId = AbpSession.GetUserId();
            var assignment = await _userDeskRepository.FirstOrDefaultAsync(ud => ud.UserId == userId)
                             ?? throw new BusinessRuleException("AdvisorNotAssignedToDesk");
            var session = await _manager.OpenAsync(userId, assignment.DeskId);
            try
            {
                await CurrentUnitOfWork.SaveChangesAsync();
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException)
            {
                // Otra apertura simultánea ganó el único parcial (DeskId o UserId con EndTime NULL).
                throw new BusinessRuleException("DeskOccupied");
            }
            return await GetAsync(session.Id);
        }

        public async Task<DeskSessionDto> Heartbeat()
        {
            var session = await _manager.HeartbeatAsync(AbpSession.GetUserId());
            await CurrentUnitOfWork.SaveChangesAsync();
            return await GetAsync(session.Id);
        }

        public async Task Close()
        {
            await _manager.CloseForUserAsync(AbpSession.GetUserId(), DeskSessionEndReasons.Closed);
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_DeskSessions_ChangeStatus)]
        public async Task<ListResultDto<DeskSessionDto>> GetActive()
        {
            var items = await Project(_sessionRepository.GetAll().Where(s => s.EndTime == null)).OrderBy(s => s.DeskName).ToListAsync();
            return new ListResultDto<DeskSessionDto>(items);
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_DeskSessions_ChangeStatus)]
        public async Task ForceClose(EntityDto<int> input)
        {
            await _manager.ForceCloseAsync(input.Id);
            Logger.Warn($"Sesión de punto {input.Id} cerrada por el supervisor {AbpSession.UserId}");
        }

        private Task<DeskSessionDto> GetAsync(int id) => Project(_sessionRepository.GetAll().Where(s => s.Id == id)).SingleAsync();

        private IQueryable<DeskSessionDto> Project(IQueryable<DeskSession> sessions) =>
            from s in sessions
            join d in _deskRepository.GetAll() on s.DeskId equals d.Id
            join u in _userRepository.GetAll() on s.UserId equals u.Id
            select new DeskSessionDto
            {
                Id = s.Id,
                DeskId = d.Id,
                DeskName = d.Name,
                UserId = u.Id,
                UserName = u.UserName,
                StartTime = s.StartTime,
                LastHeartbeatTime = s.LastHeartbeatTime,
                EndTime = s.EndTime,
                EndReason = s.EndReason
            };
    }
}
