using System;
using System.Collections.Generic;
using Abp.Authorization.Users;
using Abp.Extensions;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.ValueObjects;

namespace StarterKit.Project.Authorization.Users
{
    /// <summary>
    /// Usuario de ABP extendido con la tabla <c>user</c> del enunciado: identificación (cifrada), estado y aprobación.
    /// <see cref="AbpUserBase.IsActive"/> se deriva del estado (<c>IsActive = StatusId == ACT</c>); los cambios de estado
    /// pasan por los métodos de esta clase. Las reglas que necesitan otros agregados (último administrador, cupo del punto,
    /// duplicados) están en <c>UserAdministrationManager</c>.
    /// </summary>
    public class User : AbpUser<User>
    {
        public const int MaxIdentificationLength = 1100; // columna cifrada (ADR-002)
        public const int MaxRejectionReasonLength = 250;

        public static readonly TimeSpan PasswordResetCodeLifetime = TimeSpan.FromMinutes(30);

        /// <summary>Identificación validada por <see cref="Identification"/>; EF la cifra (enc:v1).</summary>
        public string Identification { get; private set; }

        public string StatusId { get; private set; } = UserStatusIds.Active;

        /// <summary>Quién aprobó o rechazó (<c>userapproval</c>).</summary>
        public long? ApproverUserId { get; private set; }

        /// <summary>Cuándo se aprobó o rechazó (<c>dateapproval</c>), UTC.</summary>
        public DateTime? ApprovalTime { get; private set; }

        public string RejectionReason { get; private set; }

        public DateTime? PasswordResetCodeExpireTime { get; private set; }

        public static string CreateRandomPassword()
        {
            return Guid.NewGuid().ToString("N").Truncate(16);
        }

        public static User CreateTenantAdminUser(int tenantId, string emailAddress)
        {
            var user = new User
            {
                TenantId = tenantId,
                UserName = StaticUserNames.Admin,
                Name = StaticUserNames.Admin,
                Surname = StaticUserNames.Admin,
                EmailAddress = emailAddress,
                Roles = new List<UserRole>()
            };

            user.SetNormalizedNames();

            return user;
        }

        public void SetIdentification(Identification identification)
        {
            if (identification == null)
            {
                throw new ArgumentNullException(nameof(identification));
            }

            Identification = identification.Value;
        }

        public bool HasStatus(string statusId) => StatusId == statusId;

        /// <summary>Alta hecha por alguien sin permiso de aprobación (Supervisor): queda PEN e inactivo. Sólo antes de guardar.</summary>
        public void MarkPendingApproval()
        {
            if (!IsTransient())
            {
                throw new InvalidOperationException("Sólo un usuario nuevo puede quedar pendiente de aprobación.");
            }

            SetStatus(UserStatusIds.PendingApproval);
        }

        /// <summary>PEN → ACT. Lanza <c>UserNotPendingApproval</c>.</summary>
        public void Approve(long approverUserId, DateTime now)
        {
            EnsurePendingApproval();
            ApproverUserId = DomainGuard.PositiveId(approverUserId, nameof(approverUserId));
            ApprovalTime = now;
            RejectionReason = null;
            SetStatus(UserStatusIds.Active);
        }

        /// <summary>PEN → REC con motivo obligatorio. REC es final.</summary>
        public void Reject(long approverUserId, string reason, DateTime now)
        {
            EnsurePendingApproval();
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new BusinessRuleException("RejectionReasonRequired");
            }

            RejectionReason = DomainGuard.RequiredText(reason, nameof(reason), MaxRejectionReasonLength);
            ApproverUserId = DomainGuard.PositiveId(approverUserId, nameof(approverUserId));
            ApprovalTime = now;
            SetStatus(UserStatusIds.Rejected);
        }

        /// <summary>
        /// Cambios de estado del Admin: ACT ↔ INA, ACT → BLO, BLO → ACT (S-10). PEN y REC se manejan con
        /// <see cref="Approve"/> y <see cref="Reject"/>. Lanza <c>InvalidUserStatusTransition</c>.
        /// </summary>
        public void ChangeStatus(string newStatusId)
        {
            if (!CanChangeStatus(StatusId, newStatusId))
            {
                throw new BusinessRuleException("InvalidUserStatusTransition");
            }

            SetStatus(newStatusId);
        }

        public static bool CanChangeStatus(string from, string to)
        {
            return (from, to) switch
            {
                (UserStatusIds.Active, UserStatusIds.Inactive) => true,
                (UserStatusIds.Active, UserStatusIds.Blocked) => true,
                (UserStatusIds.Inactive, UserStatusIds.Active) => true,
                (UserStatusIds.Blocked, UserStatusIds.Active) => true,
                _ => false
            };
        }

        /// <summary>Genera un código de restablecimiento de un solo uso que vence en 30 min (S-18).</summary>
        public void StartPasswordReset(DateTime now)
        {
            SetNewPasswordResetCode();
            PasswordResetCodeExpireTime = now.Add(PasswordResetCodeLifetime);
        }

        public bool IsPasswordResetCodeValid(string code, DateTime now)
        {
            return !string.IsNullOrEmpty(code)
                   && !string.IsNullOrEmpty(PasswordResetCode)
                   && string.Equals(PasswordResetCode, code, StringComparison.Ordinal)
                   && PasswordResetCodeExpireTime.HasValue
                   && PasswordResetCodeExpireTime.Value > now;
        }

        /// <summary>Invalida el código después de usarlo.</summary>
        public void CompletePasswordReset()
        {
            PasswordResetCode = null;
            PasswordResetCodeExpireTime = null;
        }

        private void EnsurePendingApproval()
        {
            if (StatusId != UserStatusIds.PendingApproval)
            {
                throw new BusinessRuleException("UserNotPendingApproval");
            }
        }

        private void SetStatus(string statusId)
        {
            StatusId = statusId;
            IsActive = statusId == UserStatusIds.Active;
        }
    }
}
