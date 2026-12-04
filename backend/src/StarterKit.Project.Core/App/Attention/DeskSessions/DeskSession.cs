using System;
using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Attention.DeskSessions
{
    /// <summary>
    /// Ocupación exclusiva de un punto por un asesor (ADR-006). Únicos parciales <c>(DeskId)</c> y <c>(UserId)</c>
    /// <c>WHERE EndTime IS NULL</c>: dos usuarios nunca operan a la vez en el mismo punto. Nunca se borra, sólo se cierra.
    /// Los instantes son UTC.
    /// </summary>
    public class DeskSession : CreationAuditedEntity<int>
    {
        /// <summary>Sin heartbeat por este tiempo la sesión se considera abandonada (S-26).</summary>
        public static readonly TimeSpan AbandonedAfter = TimeSpan.FromMinutes(15);

        public int DeskId { get; private set; }

        public long UserId { get; private set; }

        public DateTime StartTime { get; private set; }

        public DateTime LastHeartbeatTime { get; private set; }

        public DateTime? EndTime { get; private set; }

        /// <summary>Ver <see cref="DeskSessionEndReasons"/>.</summary>
        public string EndReason { get; private set; }

        public bool IsOpen => !EndTime.HasValue;

        protected DeskSession()
        {
        }

        /// <summary>El manager valida antes que el asesor esté asignado al punto y que ninguno de los dos tenga otra sesión abierta.</summary>
        public static DeskSession Open(int deskId, long userId, DateTime now)
        {
            if (deskId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(deskId));
            }

            return new DeskSession
            {
                DeskId = deskId,
                UserId = DomainGuard.PositiveId(userId, nameof(userId)),
                StartTime = now,
                LastHeartbeatTime = now
            };
        }

        /// <summary>Lanza <c>DeskSessionClosed</c> si ya se cerró.</summary>
        public void Heartbeat(DateTime now)
        {
            EnsureOpen();
            if (now > LastHeartbeatTime)
            {
                LastHeartbeatTime = now;
            }
        }

        /// <summary>Cierra la sesión. Idempotente: si ya estaba cerrada conserva el primer cierre.</summary>
        public void Close(DateTime now, string reason)
        {
            if (!DeskSessionEndReasons.IsValid(reason))
            {
                throw new ArgumentException("Motivo de cierre inválido.", nameof(reason));
            }

            if (!IsOpen)
            {
                return;
            }

            EndTime = now;
            EndReason = reason;
        }

        public bool IsAbandoned(DateTime now) => IsOpen && now - LastHeartbeatTime > AbandonedAfter;

        /// <summary>Lanza <c>DeskSessionClosed</c> si ya se cerró. El abandono lo resuelve el manager con <see cref="IsAbandoned"/>.</summary>
        public void EnsureOpen()
        {
            if (!IsOpen)
            {
                throw new BusinessRuleException("DeskSessionClosed");
            }
        }
    }

    public static class DeskSessionEndReasons
    {
        public const int Length = 3;

        /// <summary>Cierre normal por el asesor.</summary>
        public const string Closed = "CLO";

        /// <summary>Cierre por logout.</summary>
        public const string Logout = "LOG";

        /// <summary>Abandonada: sin heartbeat por <see cref="DeskSession.AbandonedAfter"/>.</summary>
        public const string Abandoned = "ABN";

        /// <summary>Forzada por un Supervisor.</summary>
        public const string Forced = "FRC";

        public static bool IsValid(string reason) =>
            reason is Closed or Logout or Abandoned or Forced;
    }
}
