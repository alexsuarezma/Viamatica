using System;
using Abp;
using Abp.Domain.Entities;

namespace StarterKit.Project.App.Security.UserSessions
{
    /// <summary>
    /// Sesión de un usuario ligada al <c>jti</c> del token emitido en el login.
    /// Permite logout real, revocación inmediata e indicador de sesión activa/inactiva.
    /// </summary>
    public class UserSession : Entity<Guid>
    {
        public long UserId { get; private set; }

        public int? TenantId { get; private set; }

        /// <summary>Identificador único (jti) del token.</summary>
        public string Jti { get; private set; }

        public DateTime LoginTime { get; private set; }

        public DateTime ExpirationTime { get; private set; }

        public DateTime? LogoutTime { get; private set; }

        public DateTime? RevokedTime { get; private set; }

        public long? RevokedByUserId { get; private set; }

        public string ClientIp { get; private set; }

        public string UserAgent { get; private set; }

        protected UserSession()
        {
        }

        public static UserSession Start(
            long userId,
            int? tenantId,
            string jti,
            DateTime now,
            DateTime expirationTime,
            string clientIp,
            string userAgent)
        {
            Check.NotNullOrWhiteSpace(jti, nameof(jti));
            if (userId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(userId));
            }

            if (expirationTime <= now)
            {
                throw new ArgumentException("La expiración debe ser posterior al inicio.", nameof(expirationTime));
            }

            return new UserSession
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                TenantId = tenantId,
                Jti = Truncate(jti, UserSessionConsts.MaxJtiLength),
                LoginTime = now,
                ExpirationTime = expirationTime,
                ClientIp = Truncate(clientIp, UserSessionConsts.MaxClientIpLength),
                UserAgent = Truncate(userAgent, UserSessionConsts.MaxUserAgentLength)
            };
        }

        /// <summary>Cierre voluntario (logout). Idempotente.</summary>
        public void Logout(DateTime now)
        {
            LogoutTime ??= now;
        }

        /// <summary>Cierre forzado por un administrador o por cambio de estado del usuario. Idempotente.</summary>
        public void Revoke(DateTime now, long? byUserId)
        {
            if (RevokedTime.HasValue)
            {
                return;
            }

            RevokedTime = now;
            RevokedByUserId = byUserId;
        }

        public bool IsActive(DateTime now)
        {
            return !LogoutTime.HasValue && !RevokedTime.HasValue && ExpirationTime > now;
        }

        private static string Truncate(string value, int max)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            return value.Length <= max ? value : value.Substring(0, max);
        }
    }
}
