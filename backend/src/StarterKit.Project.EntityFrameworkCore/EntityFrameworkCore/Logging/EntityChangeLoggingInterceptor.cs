using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Uow;
using Abp.Runtime.Session;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Serilog;
using StarterKit.Project.App.Shared.Logging;

namespace StarterKit.Project.EntityFrameworkCore.Logging
{
    /// <summary>
    /// Registra en Serilog (categoría <c>Audit</c>) cada entidad creada, modificada o eliminada
    /// (incluido el borrado lógico: <c>IsDeleted</c> false → true se registra como Delete).
    /// Sólo se escribe tras un guardado exitoso, con el Id definitivo.
    ///
    /// Privacidad: de las propiedades modificadas se registran los nombres; los valores sólo si la propiedad
    /// no es sensible (<see cref="SensitiveDataRules"/>).
    /// Tablas excluidas por ruidosas o redundantes: auditoría de ABP (AuditLog, EntityChange*, EntityPropertyChange),
    /// intentos de login (los registra LogInManager con categoría Security), UserToken, jobs y notificaciones.
    /// Los Settings sí se registran (cambian poco y son relevantes).
    /// </summary>
    public class EntityChangeLoggingInterceptor : SaveChangesInterceptor, ISingletonDependency
    {
        public const string DeleteAction = "Delete";
        public const string CreateAction = "Create";
        public const string UpdateAction = "Update";

        private const int MaxValueLength = 200;

        private static readonly HashSet<string> ExcludedEntityTypes = new(StringComparer.Ordinal)
        {
            "AuditLog", "EntityChange", "EntityChangeSet", "EntityPropertyChange",
            "UserLoginAttempt", "UserToken", "BackgroundJobInfo",
            "NotificationInfo", "UserNotificationInfo", "TenantNotificationInfo", "NotificationSubscriptionInfo"
        };

        private readonly IAbpSession _session;
        private readonly ICurrentUnitOfWorkProvider _uowProvider;
        private readonly ILogger _logger;
        private readonly ConditionalWeakTable<DbContext, List<PendingEntry>> _pending = new();

        public EntityChangeLoggingInterceptor(IAbpSession session, ICurrentUnitOfWorkProvider uowProvider)
            : this(session, uowProvider, Log.Logger)
        {
        }

        public EntityChangeLoggingInterceptor(IAbpSession session, ICurrentUnitOfWorkProvider uowProvider, ILogger logger)
        {
            _session = session;
            _uowProvider = uowProvider;
            _logger = logger.ForContext<EntityChangeLoggingInterceptor>();
        }

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            Capture(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Capture(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        {
            Flush(eventData.Context);
            return base.SavedChanges(eventData, result);
        }

        public override ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            Flush(eventData.Context);
            return base.SavedChangesAsync(eventData, result, cancellationToken);
        }

        public override void SaveChangesFailed(DbContextErrorEventData eventData)
        {
            Discard(eventData.Context);
            base.SaveChangesFailed(eventData);
        }

        public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
        {
            Discard(eventData.Context);
            return base.SaveChangesFailedAsync(eventData, cancellationToken);
        }

        private void Capture(DbContext context)
        {
            if (context == null)
            {
                return;
            }

            try
            {
                var entries = new List<PendingEntry>();
                foreach (var entry in context.ChangeTracker.Entries())
                {
                    var pending = Describe(entry);
                    if (pending != null)
                    {
                        entries.Add(pending);
                    }
                }

                if (entries.Count > 0)
                {
                    _pending.AddOrUpdate(context, entries);
                }
            }
            catch (Exception ex)
            {
                // La auditoría nunca debe romper el guardado.
                _logger.Warning(ex, "No se pudo preparar el registro de auditoría de cambios");
            }
        }

        /// <summary>
        /// SavedChanges ocurre antes del commit de la unidad de trabajo de ABP. Con UoW activa los eventos
        /// (con el Id ya resuelto) se difieren a <c>Completed</c> y se descartan si falla o se revierte;
        /// sin UoW, o con UoW no transaccional (no hay commit que esperar), se escriben de inmediato.
        /// </summary>
        private void Flush(DbContext context)
        {
            if (context == null || !_pending.TryGetValue(context, out var entries))
            {
                return;
            }

            _pending.Remove(context);

            try
            {
                var events = entries.Select(ToAuditEvent).ToList();
                var uow = _uowProvider?.Current;
                if (uow == null || uow.Options?.IsTransactional == false)
                {
                    Write(events);
                }
                else
                {
                    uow.Completed += (_, _) => Write(events);
                }
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "No se pudo preparar el registro de auditoría de cambios");
            }
        }

        private AuditEvent ToAuditEvent(PendingEntry entry)
        {
            // El Id definitivo (generado por la BD) sólo existe tras guardar.
            var entityId = entry.Entry.Metadata.FindPrimaryKey() is { } key
                ? string.Join(",", key.Properties.Select(p => entry.Entry.Property(p.Name).CurrentValue))
                : string.Empty;

            return new AuditEvent(entry, entityId, _session.UserId, _session.TenantId);
        }

        private void Write(List<AuditEvent> events)
        {
            try
            {
                foreach (var e in events)
                {
                    _logger
                        .ForContext(LogCategories.PropertyName, LogCategories.Audit)
                        .ForContext("Action", e.Entry.Action)
                        .ForContext("EntityType", e.Entry.EntityType)
                        .ForContext("EntityId", e.EntityId)
                        .ForContext("UserId", e.UserId)
                        .ForContext("TenantId", e.TenantId)
                        .ForContext("ChangedProperties", e.Entry.ChangedProperties, destructureObjects: true)
                        .ForContext("Values", e.Entry.Values, destructureObjects: true)
                        .Information("{Action} {EntityType} {EntityId} por {UserId}", e.Entry.Action, e.Entry.EntityType, e.EntityId, e.UserId);
                }
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "No se pudo escribir el registro de auditoría de cambios");
            }
        }

        private void Discard(DbContext context)
        {
            if (context != null)
            {
                _pending.Remove(context);
            }
        }

        /// <summary>Convierte una entrada del change tracker en un registro pendiente; null si no se audita.</summary>
        internal static PendingEntry Describe(EntityEntry entry)
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                return null;
            }

            var clrType = entry.Metadata.ClrType;
            if (ExcludedEntityTypes.Contains(clrType.Name))
            {
                return null;
            }

            string action;
            var changed = new List<string>();
            var values = new Dictionary<string, object>();

            if (entry.State == EntityState.Added)
            {
                action = CreateAction;
                foreach (var property in entry.Properties)
                {
                    AddProperty(entry, property, changed, values);
                }
            }
            else if (entry.State == EntityState.Deleted)
            {
                action = DeleteAction;
            }
            else
            {
                // EF marca como modificadas todas las propiedades de entidades "attached"; sólo cuentan las que cambian de valor.
                var modified = entry.Properties
                    .Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue))
                    .ToList();
                if (modified.Count == 0)
                {
                    return null;
                }

                var isDeleted = modified.FirstOrDefault(p => p.Metadata.Name == "IsDeleted");
                action = isDeleted != null && isDeleted.CurrentValue is true && isDeleted.OriginalValue is not true
                    ? DeleteAction
                    : UpdateAction;

                foreach (var property in modified)
                {
                    AddProperty(entry, property, changed, values);
                }
            }

            return new PendingEntry(entry, action, clrType.Name, changed, values);
        }

        private static void AddProperty(EntityEntry entry, PropertyEntry property, List<string> changed, Dictionary<string, object> values)
        {
            var name = property.Metadata.Name;
            changed.Add(name);

            if (property.Metadata.IsPrimaryKey())
            {
                return; // el Id ya va en EntityId (y en altas es temporal hasta guardar)
            }

            if (IsSensitiveProperty(entry, property))
            {
                return;
            }

            values[name] = ToLoggable(property.CurrentValue);
        }

        private static bool IsSensitiveProperty(EntityEntry entry, PropertyEntry property)
        {
            var metadata = property.Metadata;
            if (SensitiveDataRules.IsSensitiveName(metadata.Name) || SensitiveDataRules.IsSensitive(metadata.PropertyInfo))
            {
                return true;
            }

            // Tipos owned con datos personales (p. ej. EmergencyContact de Member: nombre y teléfono de un tercero).
            if (entry.Metadata.IsOwned() && SensitiveDataRules.IsSensitiveName(entry.Metadata.ClrType.Name))
            {
                return true;
            }

            // Columnas cifradas (correo, identificación): nunca se registra su valor.
            if (metadata.GetValueConverter()?.GetType().Name == "EncryptedStringConverter")
            {
                return true;
            }

            // Setting guarda pares nombre/valor: el valor es sensible según el NOMBRE del setting
            // (p. ej. Abp.Net.Mail.Smtp.Password).
            if (entry.Metadata.ClrType.Name == "Setting" && metadata.Name == "Value")
            {
                var settingName = entry.Metadata.FindProperty("Name") != null ? entry.Property("Name").CurrentValue as string : null;
                return string.IsNullOrEmpty(settingName) || SensitiveDataRules.IsSensitiveName(settingName);
            }

            return false;
        }

        private static object ToLoggable(object value)
        {
            switch (value)
            {
                case null:
                    return null;
                case string s:
                    return s.Length > MaxValueLength ? s.Substring(0, MaxValueLength) + "…" : s;
                case bool or byte or short or int or long or decimal or double or float or Guid or DateTime or DateTimeOffset or TimeSpan:
                    return value;
                default:
                    var text = value.ToString() ?? string.Empty;
                    return text.Length > MaxValueLength ? text.Substring(0, MaxValueLength) + "…" : text;
            }
        }

        private sealed class AuditEvent
        {
            public AuditEvent(PendingEntry entry, string entityId, long? userId, int? tenantId)
            {
                Entry = entry;
                EntityId = entityId;
                UserId = userId;
                TenantId = tenantId;
            }

            public PendingEntry Entry { get; }
            public string EntityId { get; }
            public long? UserId { get; }
            public int? TenantId { get; }
        }

        internal sealed class PendingEntry
        {
            public PendingEntry(EntityEntry entry, string action, string entityType, List<string> changedProperties, Dictionary<string, object> values)
            {
                Entry = entry;
                Action = action;
                EntityType = entityType;
                ChangedProperties = changedProperties;
                Values = values;
            }

            public EntityEntry Entry { get; }
            public string Action { get; }
            public string EntityType { get; }
            public List<string> ChangedProperties { get; }
            public Dictionary<string, object> Values { get; }
        }
    }
}
