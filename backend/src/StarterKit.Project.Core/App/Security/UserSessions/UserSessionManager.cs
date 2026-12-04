using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Transactions;
using Abp.Domain.Repositories;
using Abp.Domain.Services;
using Abp.Runtime.Caching;
using Abp.Timing;
using Abp.UI;

namespace StarterKit.Project.App.Security.UserSessions
{
    /// <summary>
    /// Reglas de ciclo de vida de <see cref="UserSession"/>. Consulta si un jti sigue vigente
    /// con una caché de expiración absoluta de 1 min para no ir a la BD
    /// en cada request. Cada cierre se confirma en su propia unidad de trabajo y sólo entonces invalida la caché.
    /// </summary>
    public class UserSessionManager : DomainService
    {
        public const string CacheName = "App.UserSessions.Valid";
        public static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(1);

        private readonly IRepository<UserSession, Guid> _sessionRepository;
        private readonly ICacheManager _cacheManager;

        public UserSessionManager(IRepository<UserSession, Guid> sessionRepository, ICacheManager cacheManager)
        {
            _sessionRepository = sessionRepository;
            _cacheManager = cacheManager;
            LocalizationSourceName = ProjectConsts.LocalizationSourceName;
        }

        public virtual async Task<UserSession> StartAsync(
            long userId, int? tenantId, string jti, DateTime expirationTime, string clientIp, string userAgent)
        {
            var session = UserSession.Start(userId, tenantId, jti, Clock.Now, expirationTime, clientIp, userAgent);
            using var uow = UnitOfWorkManager.Begin(TransactionScopeOption.RequiresNew);
            await _sessionRepository.InsertAsync(session);
            await uow.CompleteAsync();
            return session;
        }

        /// <summary>Logout: cierra la sesión del jti. Devuelve false si no existe o ya estaba cerrada.</summary>
        public virtual async Task<bool> EndAsync(string jti)
        {
            using (var uow = UnitOfWorkManager.Begin(TransactionScopeOption.RequiresNew))
            {
                var session = await _sessionRepository.FirstOrDefaultAsync(s => s.Jti == jti);
                if (session == null || session.LogoutTime.HasValue || session.RevokedTime.HasValue)
                {
                    return false;
                }

                session.Logout(Clock.Now);
                await _sessionRepository.UpdateAsync(session);
                await uow.CompleteAsync();
            }

            await InvalidateAsync(jti);
            return true;
        }

        /// <summary>
        /// Revoca una sesión. No permite revocar la sesión del token con el que se hace la llamada
        /// (<paramref name="currentJti"/>): para eso está el logout.
        /// </summary>
        public virtual async Task RevokeAsync(Guid sessionId, long? byUserId, string currentJti)
        {
            string jti;
            using (var uow = UnitOfWorkManager.Begin(TransactionScopeOption.RequiresNew))
            {
                var session = await _sessionRepository.GetAsync(sessionId);
                if (!string.IsNullOrEmpty(currentJti) && currentJti == session.Jti)
                {
                    throw new UserFriendlyException(L("CannotRevokeOwnSession"));
                }

                session.Revoke(Clock.Now, byUserId);
                await _sessionRepository.UpdateAsync(session);
                await uow.CompleteAsync();
                jti = session.Jti;
            }

            await InvalidateAsync(jti);
        }

        /// <summary>Revoca todas las sesiones vigentes de un usuario (inactivación, bloqueo, restablecimiento).</summary>
        public virtual async Task RevokeAllAsync(long userId, long? byUserId)
        {
            List<UserSession> active;
            using (var uow = UnitOfWorkManager.Begin(TransactionScopeOption.RequiresNew))
            {
                var now = Clock.Now;
                active = await _sessionRepository.GetAllListAsync(s =>
                    s.UserId == userId && s.LogoutTime == null && s.RevokedTime == null && s.ExpirationTime > now);

                foreach (var session in active)
                {
                    session.Revoke(now, byUserId);
                    await _sessionRepository.UpdateAsync(session);
                }

                await uow.CompleteAsync();
            }

            foreach (var session in active)
            {
                await InvalidateAsync(session.Jti);
            }
        }

        /// <summary>True si el token ya no es válido: sesión inexistente, cerrada, revocada o vencida.</summary>
        public virtual async Task<bool> IsRevokedAsync(string jti)
        {
            if (string.IsNullOrWhiteSpace(jti))
            {
                return true;
            }

            var cache = GetCache();
            var cached = await cache.GetOrDefaultAsync(jti);
            if (cached is bool known)
            {
                return !known;
            }

            bool valid;
            using (var uow = UnitOfWorkManager.Begin(TransactionScopeOption.RequiresNew))
            {
                var session = await _sessionRepository.FirstOrDefaultAsync(s => s.Jti == jti);
                valid = session != null && session.IsActive(Clock.Now);
                await uow.CompleteAsync();
            }

            // Expiración ABSOLUTA (no deslizante): un token revocado no vive más de CacheDuration en caché.
            await cache.SetAsync(jti, valid, slidingExpireTime: null, absoluteExpireTime: DateTimeOffset.UtcNow.Add(CacheDuration));
            return !valid;
        }

        private ICache GetCache()
        {
            return _cacheManager.GetCache(CacheName);
        }

        private Task InvalidateAsync(string jti)
        {
            return GetCache().RemoveAsync(jti);
        }
    }
}
