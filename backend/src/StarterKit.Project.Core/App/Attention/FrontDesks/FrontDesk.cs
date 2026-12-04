using System;
using System.Collections.Generic;
using System.Linq;
using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Attention.FrontDesks
{
    /// <summary>
    /// Punto de atención (<c>frontdesk</c>), raíz del agregado con sus asignaciones (<see cref="UserDesk"/>).
    /// Cada asignación modifica la raíz (<see cref="LastAssignmentTime"/>) para que el token de concurrencia <c>xmin</c>
    /// detecte dos asignaciones simultáneas al mismo punto (ADR-006).
    /// </summary>
    public class FrontDesk : FullAuditedEntity<int>
    {
        public const int MaxNameLength = 50;

        /// <summary>Máximo de asesores ACT asignados a un punto (S-23).</summary>
        public const int MaxAdvisors = 2;

        private readonly List<UserDesk> _userDesks = new();

        public string Name { get; private set; }

        public bool IsActive { get; private set; }

        public DateTime? LastAssignmentTime { get; private set; }

        public IReadOnlyCollection<UserDesk> UserDesks => _userDesks.AsReadOnly();

        protected FrontDesk()
        {
        }

        public static FrontDesk Create(string name)
        {
            var desk = new FrontDesk { IsActive = true };
            desk.Rename(name);
            return desk;
        }

        public void Rename(string name)
        {
            Name = DomainGuard.RequiredText(name, nameof(name), MaxNameLength);
        }

        public void Activate() => IsActive = true;

        /// <summary>El manager verifica antes que no tenga sesión abierta ni turnos pendientes del día (S-25).</summary>
        public void Deactivate() => IsActive = false;

        public bool HasAdvisor(long userId) => _userDesks.Any(d => d.UserId == userId);

        /// <summary>
        /// Asigna un asesor. <paramref name="activeAdvisorCount"/> son los asesores ACT ya asignados (lo calcula el manager,
        /// porque el estado vive en <c>User</c>). Que el usuario sea asesor ACT y no tenga otro punto también lo valida el manager.
        /// </summary>
        public UserDesk AssignAdvisor(long userId, int activeAdvisorCount, DateTime now)
        {
            DomainGuard.PositiveId(userId, nameof(userId));
            if (!IsActive)
            {
                throw new BusinessRuleException("DeskInactive");
            }

            if (HasAdvisor(userId))
            {
                throw new BusinessRuleException("AdvisorAlreadyAssigned");
            }

            if (activeAdvisorCount >= MaxAdvisors)
            {
                throw new BusinessRuleException("DeskMaxAdvisorsReached", MaxAdvisors);
            }

            var assignment = UserDesk.Create(Id, userId);
            _userDesks.Add(assignment);
            LastAssignmentTime = now;
            return assignment;
        }

        /// <summary>Quita la asignación (borrado lógico de <see cref="UserDesk"/>). El manager verifica que no tenga sesión abierta.</summary>
        public void UnassignAdvisor(long userId, DateTime now)
        {
            var assignment = _userDesks.FirstOrDefault(d => d.UserId == userId);
            if (assignment == null)
            {
                throw new BusinessRuleException("AdvisorNotAssignedToDesk");
            }

            _userDesks.Remove(assignment);
            LastAssignmentTime = now;
        }

        /// <summary>
        /// Un asesor asignado vuelve a ACT (lo valida el manager con el cupo): se toca la raíz para que <c>xmin</c> detecte
        /// una asignación simultánea al mismo punto. Lanza <c>DeskMaxAdvisorsReached</c>.
        /// </summary>
        public void RegisterAdvisorReactivation(long userId, int activeAdvisorCount, DateTime now)
        {
            if (!HasAdvisor(userId))
            {
                throw new BusinessRuleException("AdvisorNotAssignedToDesk");
            }

            if (activeAdvisorCount >= MaxAdvisors)
            {
                throw new BusinessRuleException("DeskMaxAdvisorsReached", MaxAdvisors);
            }

            LastAssignmentTime = now;
        }
    }
}
