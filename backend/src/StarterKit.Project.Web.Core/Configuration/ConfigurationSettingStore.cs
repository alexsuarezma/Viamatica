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
            // Sólo a nivel de aplicación; los niveles tenant/usuario caen a este por la jerarquía de ABP.
            if (!userId.HasValue && !tenantId.HasValue && TryGetOverride(name, out var value))
            {
                return new SettingInfo(null, null, name, value);
            }

            return await base.GetSettingOrNullAsync(tenantId, userId, name);
        }

        public override SettingInfo GetSettingOrNull(int? tenantId, long? userId, string name)
        {
            if (!userId.HasValue && !tenantId.HasValue && TryGetOverride(name, out var value))
            {
                return new SettingInfo(null, null, name, value);
            }

            return base.GetSettingOrNull(tenantId, userId, name);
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
