using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Configuration;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;

namespace StarterKit.Project.Configuration
{
    /// <summary>
    /// Store de settings que da prioridad a los valores SMTP de la configuración (variables de entorno)
    /// sobre los de la BD: así el correo funciona en Docker (Mailpit) sin escribir credenciales en la BD.
    /// </summary>
    public class ConfigurationSettingStore : SettingStore
    {
        private readonly SmtpSettingOverrides _overrides;
        private readonly ISettingDefinitionManager _definitionManager;
        private readonly ISettingEncryptionService _encryptionService;

        public ConfigurationSettingStore(
            IRepository<Setting, long> settingRepository,
            IUnitOfWorkManager unitOfWorkManager,
            SmtpSettingOverrides overrides,
            ISettingDefinitionManager definitionManager,
            ISettingEncryptionService encryptionService)
            : base(settingRepository, unitOfWorkManager)
        {
            _overrides = overrides;
            _definitionManager = definitionManager;
            _encryptionService = encryptionService;
        }

        public override async Task<SettingInfo> GetSettingOrNullAsync(int? tenantId, long? userId, string name)
        {
            // Nivel aplicación y tenant (con multi-tenancy desactivado ABP lee los settings de aplicación
            // como settings del tenant Default); nunca a nivel de usuario.
            if (!userId.HasValue && TryGetOverride(name, out var value))
            {
                return new SettingInfo(null, null, name, value);
            }

            return await base.GetSettingOrNullAsync(tenantId, userId, name);
        }

        public override SettingInfo GetSettingOrNull(int? tenantId, long? userId, string name)
        {
            if (!userId.HasValue && TryGetOverride(name, out var value))
            {
                return new SettingInfo(null, null, name, value);
            }

            return base.GetSettingOrNull(tenantId, userId, name);
        }

        // El SettingManager de ABP arma su caché con GetAllList(Async), no con GetSettingOrNull, y con
        // multi-tenancy desactivado lee los settings de aplicación del tenant Default (Id 1): sin estos
        // overrides la configuración SMTP nunca se aplicaba y el envío iba a 127.0.0.1.
        public override async Task<List<SettingInfo>> GetAllListAsync(int? tenantId, long? userId)
        {
            return Merge(tenantId, userId, await base.GetAllListAsync(tenantId, userId));
        }

        public override List<SettingInfo> GetAllList(int? tenantId, long? userId)
        {
            return Merge(tenantId, userId, base.GetAllList(tenantId, userId));
        }

        private List<SettingInfo> Merge(int? tenantId, long? userId, List<SettingInfo> stored)
        {
            if (userId.HasValue || _overrides.Values.Count == 0)
            {
                return stored;
            }

            var merged = stored.Where(s => !_overrides.Values.ContainsKey(s.Name)).ToList();
            foreach (var name in _overrides.Values.Keys)
            {
                TryGetOverride(name, out var value);
                merged.Add(new SettingInfo(null, null, name, value));
            }

            return merged;
        }

        private bool TryGetOverride(string name, out string value)
        {
            if (!_overrides.Values.TryGetValue(name, out value))
            {
                return false;
            }

            // El SettingManager espera el valor tal como se guarda (cifrado si el setting lo exige, p. ej. la contraseña SMTP).
            var definition = _definitionManager.GetSettingDefinition(name);
            if (definition.IsEncrypted)
            {
                value = _encryptionService.Encrypt(definition, value);
            }

            return true;
        }
    }
}
