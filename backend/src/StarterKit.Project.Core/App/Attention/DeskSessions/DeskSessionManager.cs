using System;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.Domain.Services;
using Abp.Timing;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Attention.DeskSessions
{
    /// <summary>
    /// Ocupación exclusiva de un punto (ADR-006, S-26, S-27). Las sesiones abandonadas (15 min sin heartbeat) se cierran
    /// de forma perezosa aquí y de forma periódica con <c>sp_close_stale_desk_sessions</c>. Los únicos parciales de la BD
    /// respaldan la exclusividad ante dos aperturas simultáneas.
    /// </summary>
    public class DeskSessionManager : DomainService
    {
        private readonly IRepository<DeskSession> _sessionRepository;
        private readonly IRepository<FrontDesk> _deskRepository;
        private readonly IRepository<UserDesk> _userDeskRepository;

        public DeskSessionManager(
            IRepository<DeskSession> sessionRepository,
            IRepository<FrontDesk> deskRepository,
            IRepository<UserDesk> userDeskRepository)
        {
            _sessionRepository = sessionRepository;
            _deskRepository = deskRepository;
            _userDeskRepository = userDeskRepository;
        }

        /// <summary>
        /// Abre la sesión del asesor en su punto. Si ya la tiene abierta en ese punto, la devuelve (idempotente).
        /// Lanza <c>DeskInactive</c>, <c>AdvisorNotAssignedToDesk</c>, <c>UserHasOpenDeskSession</c> o <c>DeskOccupied</c>.
        /// </summary>
        public virtual async Task<DeskSession> OpenAsync(long userId, int deskId)
        {
            var now = Clock.Now;
            var desk = await _deskRepository.GetAsync(deskId);
            if (!desk.IsActive)
            {
                throw new BusinessRuleException("DeskInactive");
            }

            if (await _userDeskRepository.CountAsync(ud => ud.DeskId == deskId && ud.UserId == userId) == 0)
            {
                throw new BusinessRuleException("AdvisorNotAssignedToDesk");
            }

            var own = await CloseIfAbandonedAsync(await FindOpenByUserAsync(userId), now);
            if (own != null)
            {
                if (own.DeskId == deskId)
                {
                    return own;
                }

                throw new BusinessRuleException("UserHasOpenDeskSession");
            }

            var occupant = await CloseIfAbandonedAsync(
                await _sessionRepository.FirstOrDefaultAsync(s => s.DeskId == deskId && s.EndTime == null), now);
            if (occupant != null)
            {
                throw new BusinessRuleException("DeskOccupied");
            }

            var session = DeskSession.Open(deskId, userId, now);
            await _sessionRepository.InsertAsync(session);
            return session;
        }

        /// <summary>Lanza <c>DeskSessionRequired</c> si no hay sesión y <c>DeskSessionClosed</c> si estaba abandonada.</summary>
        public virtual async Task<DeskSession> HeartbeatAsync(long userId)
        {
            var session = await GetActiveAsync(userId);
            session.Heartbeat(Clock.Now);
            return session;
        }

        /// <summary>
        /// Las operaciones de atención exigen una sesión activa del asesor en el punto del turno (S-27).
        /// Lanza <c>DeskSessionRequired</c>, <c>DeskSessionClosed</c> o <c>TicketNotInAdvisorDesk</c>.
        /// </summary>
        public virtual async Task<DeskSession> EnsureActiveAsync(long userId, int deskId)
        {
            var session = await GetActiveAsync(userId);
            if (session.DeskId != deskId)
            {
                throw new BusinessRuleException("TicketNotInAdvisorDesk");
            }

            return session;
        }

        /// <summary>Cierre por el propio asesor (<c>CLO</c>), por logout (<c>LOG</c>) o por cambio de estado. Idempotente.</summary>
        public virtual async Task CloseForUserAsync(long userId, string reason)
        {
            var session = await FindOpenByUserAsync(userId);
            session?.Close(Clock.Now, reason);
        }

        /// <summary>Cierre forzado por un Supervisor (<c>FRC</c>).</summary>
        public virtual async Task ForceCloseAsync(int sessionId)
        {
            var session = await _sessionRepository.GetAsync(sessionId);
            session.Close(Clock.Now, DeskSessionEndReasons.Forced);
        }

        public virtual async Task<bool> HasOpenSessionAsync(int deskId) =>
            await _sessionRepository.CountAsync(s => s.DeskId == deskId && s.EndTime == null) > 0;

        public virtual async Task<bool> HasOpenSessionAsync(long userId, int deskId) =>
            await _sessionRepository.CountAsync(s => s.UserId == userId && s.DeskId == deskId && s.EndTime == null) > 0;

        private async Task<DeskSession> GetActiveAsync(long userId)
        {
            var session = await FindOpenByUserAsync(userId);
            if (session == null)
            {
                throw new BusinessRuleException("DeskSessionRequired");
            }

            if (session.IsAbandoned(Clock.Now))
            {
                // No se cierra aquí: la excepción revierte la UoW. La cierra la próxima apertura o el job periódico.
                throw new BusinessRuleException("DeskSessionClosed");
            }

            return session;
        }

        private Task<DeskSession> FindOpenByUserAsync(long userId) =>
            _sessionRepository.FirstOrDefaultAsync(s => s.UserId == userId && s.EndTime == null);

        /// <summary>Devuelve la sesión si sigue viva; si estaba abandonada la cierra con <c>ABN</c> y devuelve null.</summary>
        private async Task<DeskSession> CloseIfAbandonedAsync(DeskSession session, DateTime now)
        {
            if (session == null || !session.IsAbandoned(now))
            {
                return session;
            }

            session.Close(now, DeskSessionEndReasons.Abandoned);
            // Se guarda antes de abrir la nueva: el único parcial (EndTime IS NULL) no admite dos abiertas a la vez.
            await CurrentUnitOfWork.SaveChangesAsync();
            return null;
        }
    }
}
