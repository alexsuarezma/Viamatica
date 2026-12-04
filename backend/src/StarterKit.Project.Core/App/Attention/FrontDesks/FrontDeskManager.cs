using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Entities;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.Timing;
using StarterKit.Project.App.Attention.AttentionStatuses;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Time;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Attention.FrontDesks
{
    /// <summary>
    /// Reglas del punto de atención que cruzan agregados: asesores ACT con rol Asesor, un punto por asesor, máximo 2 asesores
    /// ACT (S-22, S-23, S-24), punto en uso (S-25) y nombre único. La concurrencia la respalda <c>xmin</c>: ABP convierte el
    /// conflicto en <see cref="AbpDbConcurrencyException"/> y aquí se traduce a <c>DeskConcurrentModification</c>.
    /// </summary>
    public class FrontDeskManager : ProjectDomainServiceBase
    {
        private readonly IRepository<FrontDesk> _deskRepository;
        private readonly IRepository<UserDesk> _userDeskRepository;
        private readonly IRepository<User, long> _userRepository;
        private readonly IRepository<Ticket> _ticketRepository;
        private readonly UserManager _userManager;
        private readonly DeskSessionManager _deskSessionManager;
        private readonly IBusinessClock _businessClock;

        public FrontDeskManager(
            IRepository<FrontDesk> deskRepository,
            IRepository<UserDesk> userDeskRepository,
            IRepository<User, long> userRepository,
            IRepository<Ticket> ticketRepository,
            UserManager userManager,
            DeskSessionManager deskSessionManager,
            IBusinessClock businessClock)
        {
            _deskRepository = deskRepository;
            _userDeskRepository = userDeskRepository;
            _userRepository = userRepository;
            _ticketRepository = ticketRepository;
            _userManager = userManager;
            _deskSessionManager = deskSessionManager;
            _businessClock = businessClock;
        }

        /// <summary>Lanza <c>DeskNameAlreadyExists</c>.</summary>
        public virtual async Task<FrontDesk> CreateAsync(string name)
        {
            var desk = FrontDesk.Create(name);
            await EnsureUniqueNameAsync(desk.Name, null);
            await _deskRepository.InsertAsync(desk);
            return desk;
        }

        public virtual async Task RenameAsync(FrontDesk desk, string name)
        {
            desk.Rename(name);
            await EnsureUniqueNameAsync(desk.Name, desk.Id);
        }

        /// <summary>Lanza <c>DeskInUse</c> si tiene sesión abierta o turnos pendientes del día.</summary>
        public virtual async Task DeactivateAsync(FrontDesk desk)
        {
            await EnsureNotInUseAsync(desk.Id);
            desk.Deactivate();
        }

        /// <summary>Borrado lógico del punto y de sus asignaciones. Lanza <c>DeskInUse</c>.</summary>
        public virtual async Task DeleteAsync(int deskId)
        {
            await EnsureNotInUseAsync(deskId);
            var desk = await GetWithAdvisorsAsync(deskId);
            foreach (var userId in desk.UserDesks.Select(d => d.UserId).ToList())
            {
                desk.UnassignAdvisor(userId, Clock.Now);
            }

            await _deskRepository.DeleteAsync(desk);
        }

        /// <summary>
        /// Lanza <c>UserIsNotActiveAdvisor</c>, <c>AdvisorAlreadyAssigned</c>, <c>DeskInactive</c>, <c>DeskMaxAdvisorsReached</c>
        /// o <c>DeskConcurrentModification</c>.
        /// </summary>
        public virtual async Task<UserDesk> AssignAdvisorAsync(int deskId, long userId)
        {
            var user = await _userRepository.GetAsync(userId);
            if (!user.HasStatus(UserStatusIds.Active) || !await _userManager.IsInRoleAsync(user, StaticRoleNames.Tenants.Advisor))
            {
                throw new BusinessRuleException("UserIsNotActiveAdvisor");
            }

            if (await _userDeskRepository.CountAsync(ud => ud.UserId == userId) > 0)
            {
                throw new BusinessRuleException("AdvisorAlreadyAssigned");
            }

            var desk = await GetWithAdvisorsAsync(deskId);
            var assignment = desk.AssignAdvisor(userId, await CountActiveAdvisorsAsync(desk), Clock.Now);
            await SaveAsync();
            return assignment;
        }

        /// <summary>Lanza <c>AdvisorHasOpenDeskSession</c> si el asesor tiene sesión abierta en el punto (S-24).</summary>
        public virtual async Task UnassignAdvisorAsync(int deskId, long userId)
        {
            if (await _deskSessionManager.HasOpenSessionAsync(userId, deskId))
            {
                throw new BusinessRuleException("AdvisorHasOpenDeskSession");
            }

            var desk = await GetWithAdvisorsAsync(deskId);
            desk.UnassignAdvisor(userId, Clock.Now);
            await SaveAsync();
        }

        /// <summary>Quita al usuario del punto que tenga asignado (usuario eliminado, S-12). No falla si no tiene punto.</summary>
        public virtual async Task UnassignUserFromAnyDeskAsync(long userId)
        {
            var assignment = await _userDeskRepository.FirstOrDefaultAsync(ud => ud.UserId == userId);
            if (assignment == null)
            {
                return;
            }

            var desk = await GetWithAdvisorsAsync(assignment.DeskId);
            desk.UnassignAdvisor(userId, Clock.Now);
            await SaveAsync();
        }

        /// <summary>
        /// Reactivar a un asesor (INA/BLO → ACT) no puede dejar su punto con más de 2 asesores ACT (S-23).
        /// Lanza <c>DeskMaxAdvisorsReached</c>.
        /// </summary>
        public virtual async Task EnsureCanReactivateAdvisorAsync(long userId)
        {
            var assignment = await _userDeskRepository.FirstOrDefaultAsync(ud => ud.UserId == userId);
            if (assignment == null)
            {
                return;
            }

            var desk = await GetWithAdvisorsAsync(assignment.DeskId);
            desk.RegisterAdvisorReactivation(userId, await CountActiveAdvisorsAsync(desk), Clock.Now);
        }

        /// <summary>Asesores asignados al punto que están ACT (los INA/BLO asignados no ocupan cupo).</summary>
        public virtual async Task<int> CountActiveAdvisorsAsync(FrontDesk desk)
        {
            var userIds = desk.UserDesks.Select(d => d.UserId).ToList();
            if (userIds.Count == 0)
            {
                return 0;
            }

            return await _userRepository.CountAsync(u => userIds.Contains(u.Id) && u.StatusId == UserStatusIds.Active);
        }

        public virtual async Task<FrontDesk> GetWithAdvisorsAsync(int deskId)
        {
            var desk = await AsyncQueryableExecuter.FirstOrDefaultAsync(
                _deskRepository.GetAllIncluding(d => d.UserDesks).Where(d => d.Id == deskId));
            return desk ?? throw new EntityNotFoundException(typeof(FrontDesk), deskId);
        }

        private async Task EnsureNotInUseAsync(int deskId)
        {
            var today = _businessClock.Today;
            var hasPendingTickets = await _ticketRepository.CountAsync(t =>
                t.DeskId == deskId && t.BusinessDate == today &&
                t.Attentions.Any(a => a.StatusId == AttentionStatusIds.Pending || a.StatusId == AttentionStatusIds.InProgress)) > 0;

            if (hasPendingTickets || await _deskSessionManager.HasOpenSessionAsync(deskId))
            {
                throw new BusinessRuleException("DeskInUse");
            }
        }

        private async Task EnsureUniqueNameAsync(string name, int? exceptId)
        {
            var normalized = name.ToUpperInvariant();
            if (await _deskRepository.CountAsync(d => d.Name.ToUpper() == normalized && d.Id != exceptId) > 0)
            {
                throw new BusinessRuleException("DeskNameAlreadyExists");
            }
        }

        private async Task SaveAsync()
        {
            try
            {
                await CurrentUnitOfWork.SaveChangesAsync();
            }
            catch (AbpDbConcurrencyException)
            {
                throw new BusinessRuleException("DeskConcurrentModification");
            }
        }
    }
}
