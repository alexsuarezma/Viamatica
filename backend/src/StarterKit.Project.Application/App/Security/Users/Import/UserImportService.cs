using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.BackgroundJobs;
using Abp.Dependency;
using Abp.Timing;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Import;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Roles;
using StarterKit.Project.Authorization.Users;
using StarterKit.Project.Validation;
using C = StarterKit.Project.App.Security.Users.Import.UserImportColumns;

namespace StarterKit.Project.App.Security.Users.Import
{
    public interface IUserImportService
    {
        Task<ImportResultDto> ImportAsync(string fileName, long length, Stream content);

        byte[] GetTemplate(ImportFileFormat format);
    }

    /// <summary>Columnas de la plantilla de usuarios (skill <c>carga-masiva</c>).</summary>
    public static class UserImportColumns
    {
        public const string UserName = "UserName";
        public const string Name = "Name";
        public const string Surname = "Surname";
        public const string EmailAddress = "EmailAddress";
        public const string Identification = "Identification";
        public const string Role = "Role";
        public const string Password = "Password";
    }

    /// <summary>Fila de usuario lista para el alta. <see cref="GeneratePassword"/>: la fila no traía contraseña.</summary>
    public sealed record UserImportRow(NewUserData Data, bool GeneratePassword);

    /// <summary>
    /// Carga masiva de usuarios (contrato §7.2, S-55) con <see cref="UserAdministrationManager.CreateAsync"/>: quien no puede
    /// aprobar deja los usuarios en PEN. Sin contraseña se genera una válida y, si el usuario queda ACT, se le encola el correo
    /// de restablecimiento (<see cref="ImportedUserResetEmailJob"/>) (un PEN no puede usar el enlace: tras la aprobación usa "Olvidé mi contraseña").
    /// </summary>
    [AbpAuthorize(PermissionNames.Pages_Security_Users_Import)]
    public class UserImportService : ImportServiceBase<UserImportRow>, IUserImportService, ITransientDependency
    {
        private const int NameMaxLength = 64;
        private const int EmailMaxLength = 256;
        private const string PasswordSpecials = "!@#$%*-_.?";

        private static readonly string[] AllColumns = { C.UserName, C.Name, C.Surname, C.EmailAddress, C.Identification, C.Role, C.Password };

        private readonly UserAdministrationManager _manager;
        private readonly IPermissionChecker _permissionChecker;
        private readonly IBackgroundJobManager _backgroundJobManager;
        private bool _creatorCanApprove;

        public UserImportService(
            UserAdministrationManager manager,
            IPermissionChecker permissionChecker,
            IBackgroundJobManager backgroundJobManager)
        {
            _manager = manager;
            _permissionChecker = permissionChecker;
            _backgroundJobManager = backgroundJobManager;
        }

        protected override string ResourceName => "usuarios";

        public override IReadOnlyList<string> Columns => AllColumns;

        protected override IReadOnlyList<string> RequiredColumns => AllColumns.Where(c => c != C.Password).ToArray();

        protected override IReadOnlyDictionary<string, string> SampleRow => new Dictionary<string, string>
        {
            [C.UserName] = "asesor.lopez01",
            [C.Name] = "Carlos",
            [C.Surname] = "López",
            [C.EmailAddress] = "carlos.lopez@ejemplo.com",
            [C.Identification] = "0912345678",
            [C.Role] = StaticRoleNames.Tenants.Advisor,
            [C.Password] = string.Empty
        };

        protected override IReadOnlyDictionary<string, string> FieldByErrorKey => new Dictionary<string, string>
        {
            ["UserNameRulesMessage"] = C.UserName,
            ["UserNameAlreadyExists"] = C.UserName,
            ["PasswordRulesMessage"] = C.Password,
            ["RoleNotAssignable"] = C.Role,
            ["EmailAlreadyExists"] = C.EmailAddress,
            ["IdentificationAlreadyExists"] = C.Identification
        };

        public virtual Task<ImportResultDto> ImportAsync(string fileName, long length, Stream content) =>
            RunAsync(fileName, length, content);

        public virtual byte[] GetTemplate(ImportFileFormat format) => BuildTemplate(format);

        protected override async Task PrepareAsync()
        {
            _creatorCanApprove = await _permissionChecker.IsGrantedAsync(PermissionNames.Pages_Security_Users_Approve);
        }

        protected override UserImportRow Parse(ImportRow row)
        {
            var userName = Required(row, C.UserName, UserValidationRules.UserNameMaxLength);
            var name = Required(row, C.Name, NameMaxLength);
            var surname = Required(row, C.Surname, NameMaxLength);
            var email = Required(row, C.EmailAddress, EmailMaxLength);
            if (!ValidationHelper.IsEmail(email))
            {
                throw new ImportFieldException(C.EmailAddress, L("InvalidEmailAddress"));
            }

            var identificationText = Required(row, C.Identification, Identification.MaxLength);
            var identification = Field(C.Identification, () => Identification.Create(identificationText));
            var role = Required(row, C.Role, 32);
            role = StaticRoleNames.Tenants.All.FirstOrDefault(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)) ?? role;
            var password = Optional(row, C.Password, UserValidationRules.PasswordMaxLength);

            return new UserImportRow(new NewUserData(userName, name, surname, email, identification, password, role), password == null);
        }

        protected override IEnumerable<(string Field, string Value)> UniqueKeys(UserImportRow data)
        {
            yield return (C.UserName, data.Data.UserName.ToUpperInvariant());
            yield return (C.EmailAddress, data.Data.EmailAddress.ToUpperInvariant());
            yield return (C.Identification, data.Data.Identification.Value);
        }

        protected override async Task ImportRowAsync(UserImportRow data)
        {
            var newUser = data.GeneratePassword ? data.Data with { Password = GeneratePassword() } : data.Data;
            var user = await _manager.CreateAsync(newUser, _creatorCanApprove);
            if (!data.GeneratePassword || !user.HasStatus(UserStatusIds.Active))
            {
                return;
            }

            user.StartPasswordReset(Clock.Now);
            await _backgroundJobManager.EnqueueAsync<ImportedUserResetEmailJob, ImportedUserResetEmailArgs>(
                new ImportedUserResetEmailArgs { TenantId = user.TenantId, UserId = user.Id });
        }

        /// <summary>Contraseña aleatoria de 16 caracteres que cumple <see cref="UserValidationRules.PasswordRegex"/>.</summary>
        public static string GeneratePassword()
        {
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lower = "abcdefghijkmnopqrstuvwxyz";
            const string digits = "23456789";
            var all = upper + lower + digits + PasswordSpecials;

            string password;
            do
            {
                var chars = new List<char>
                {
                    Pick(upper), Pick(lower), Pick(digits), Pick(PasswordSpecials)
                };
                while (chars.Count < 16)
                {
                    chars.Add(Pick(all));
                }

                password = new string(chars.OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue)).ToArray());
            }
            while (!UserValidationRules.IsValidPassword(password));

            return password;
        }

        private static char Pick(string source) => source[RandomNumberGenerator.GetInt32(source.Length)];
    }
}
