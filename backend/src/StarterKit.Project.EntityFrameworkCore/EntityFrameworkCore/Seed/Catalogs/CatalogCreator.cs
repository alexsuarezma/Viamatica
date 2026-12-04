using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Attention.AttentionStatuses;
using StarterKit.Project.App.Attention.AttentionTypes;
using StarterKit.Project.App.Memberships.MembershipStatuses;
using StarterKit.Project.App.Memberships.PaymentMethods;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.EntityFrameworkCore.Seed.Catalogs
{
    /// <summary>
    /// Catálogos de sistema (modelo de dominio §7.1–7.5, S-50, S-51). "Agregar si no existe" por Id: no pisa descripciones
    /// editadas por el Admin; un registro de sistema borrado lógicamente se restaura. Tras insertar Ids explícitos en tablas
    /// con identidad se ajusta su secuencia (sólo PostgreSQL), para que los registros nuevos del CRUD no choquen.
    /// </summary>
    public class CatalogCreator
    {
        private readonly ProjectDbContext _context;

        public CatalogCreator(ProjectDbContext context)
        {
            _context = context;
        }

        public void Create()
        {
            Ensure<UserStatus, string>(_context.UserStatuses, new[]
            {
                UserStatus.Create(UserStatusIds.Active, "Activo", isSystem: true),
                UserStatus.Create(UserStatusIds.PendingApproval, "Pendiente de aprobación", isSystem: true),
                UserStatus.Create(UserStatusIds.Rejected, "Rechazado", isSystem: true),
                UserStatus.Create(UserStatusIds.Inactive, "Inactivo", isSystem: true),
                UserStatus.Create(UserStatusIds.Blocked, "Bloqueado", isSystem: true)
            });

            Ensure<AttentionType, string>(_context.AttentionTypes, new[]
            {
                AttentionType.Create(AttentionTypeIds.Enrollment, "Inscripción", isSystem: true),
                AttentionType.Create(AttentionTypeIds.Payment, "Pago de membresía", isSystem: true),
                AttentionType.Create(AttentionTypeIds.PlanChange, "Cambio de plan", isSystem: true),
                AttentionType.Create(AttentionTypeIds.PaymentMethodChange, "Cambio de forma de pago", isSystem: true),
                AttentionType.Create(AttentionTypeIds.Cancellation, "Cancelación de membresía", isSystem: true)
            });

            Ensure<AttentionStatus, int>(_context.AttentionStatuses, new[]
            {
                AttentionStatus.CreateSystem(AttentionStatusIds.Pending, AttentionStatusCodes.Pending, "Pendiente"),
                AttentionStatus.CreateSystem(AttentionStatusIds.InProgress, AttentionStatusCodes.InProgress, "En atención"),
                AttentionStatus.CreateSystem(AttentionStatusIds.Finished, AttentionStatusCodes.Finished, "Finalizada"),
                AttentionStatus.CreateSystem(AttentionStatusIds.Annulled, AttentionStatusCodes.Annulled, "Anulada")
            });

            Ensure<MembershipStatus, string>(_context.MembershipStatuses, new[]
            {
                MembershipStatus.Create(MembershipStatusIds.Active, "Activa", isSystem: true),
                MembershipStatus.Create(MembershipStatusIds.PlanChange, "Cambio de plan", isSystem: true),
                MembershipStatus.Create(MembershipStatusIds.Replaced, "Reemplazada", isSystem: true),
                MembershipStatus.Create(MembershipStatusIds.Cancelled, "Cancelada", isSystem: true),
                MembershipStatus.Create(MembershipStatusIds.Expired, "Vencida", isSystem: true)
            });

            Ensure<PaymentMethod, int>(_context.PaymentMethods, new[]
            {
                PaymentMethod.CreateSystem(PaymentMethodIds.Cash, "Efectivo"),
                PaymentMethod.CreateSystem(PaymentMethodIds.CreditCard, "Tarjeta de crédito"),
                PaymentMethod.CreateSystem(PaymentMethodIds.DebitCard, "Tarjeta de débito"),
                PaymentMethod.CreateSystem(PaymentMethodIds.Transfer, "Transferencia"),
                PaymentMethod.CreateSystem(PaymentMethodIds.AutomaticDebit, "Débito automático")
            });

            ResetIdentitySequence("AttentionStatuses");
            ResetIdentitySequence("PaymentMethods");
        }

        private void Ensure<TEntity, TKey>(DbSet<TEntity> set, IReadOnlyCollection<TEntity> seeds)
            where TEntity : CatalogEntity<TKey>
        {
            var ids = seeds.Select(s => s.Id).ToList();
            var existing = set.IgnoreQueryFilters().Where(e => ids.Contains(e.Id)).ToList();

            foreach (var seed in seeds)
            {
                var current = existing.FirstOrDefault(e => EqualityComparer<TKey>.Default.Equals(e.Id, seed.Id));
                if (current == null)
                {
                    set.Add(seed);
                    continue;
                }

                if (current.IsDeleted)
                {
                    current.IsDeleted = false;
                    current.DeletionTime = null;
                    current.DeleterUserId = null;
                }

                if (!current.IsSystem)
                {
                    // Un registro con el código de sistema debe estar protegido (S-50); el setter es privado en el dominio.
                    _context.Entry(current).Property(nameof(CatalogEntity<TKey>.IsSystem)).CurrentValue = true;
                }
            }

            _context.SaveChanges();
        }

        private void ResetIdentitySequence(string table)
        {
            if (!_context.Database.IsNpgsql())
            {
                return;
            }

            // Nombre de tabla constante (no proviene de entrada externa).
#pragma warning disable EF1002
            _context.Database.ExecuteSqlRaw(
                $"SELECT setval(pg_get_serial_sequence('\"{table}\"', 'Id'), GREATEST((SELECT MAX(\"Id\") FROM \"{table}\"), 1))");
#pragma warning restore EF1002
        }
    }
}
