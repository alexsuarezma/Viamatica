using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Dependency;
using StarterKit.Project.App.Shared.Import;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Authorization;
using C = StarterKit.Project.App.Members.Members.Import.MemberImportColumns;

namespace StarterKit.Project.App.Members.Members.Import
{
    public interface IMemberImportService
    {
        Task<ImportResultDto> ImportAsync(string fileName, long length, Stream content);

        byte[] GetTemplate(ImportFileFormat format);
    }

    /// <summary>Columnas de la plantilla de socios (skill <c>carga-masiva</c>).</summary>
    public static class MemberImportColumns
    {
        public const string Identification = "Identification";
        public const string FirstName = "FirstName";
        public const string LastName = "LastName";
        public const string BirthDate = "BirthDate";
        public const string Address = "Address";
        public const string Phone = "Phone";
        public const string Email = "Email";
        public const string EmergencyContactName = "EmergencyContactName";
        public const string EmergencyContactPhone = "EmergencyContactPhone";
    }

    /// <summary>Fila de socio lista para <see cref="MemberManager.RegisterAsync"/>.</summary>
    public sealed record MemberImportRow(Identification Identification, MemberDetails Details);

    /// <summary>
    /// Carga masiva de socios (contrato §7.2, S-55) con <see cref="MemberManager.RegisterAsync"/>: mismas reglas que el alta
    /// manual (edad mínima, identificación única, teléfonos, dirección).
    /// </summary>
    [AbpAuthorize(PermissionNames.Pages_Members_Members_Import)]
    public class MemberImportService : ImportServiceBase<MemberImportRow>, IMemberImportService, ITransientDependency
    {
        private const int EmailMaxLength = 120;

        private static readonly string[] AllColumns =
        {
            C.Identification, C.FirstName, C.LastName, C.BirthDate, C.Address, C.Phone, C.Email, C.EmergencyContactName,
            C.EmergencyContactPhone
        };

        private readonly MemberManager _memberManager;

        public MemberImportService(MemberManager memberManager)
        {
            _memberManager = memberManager;
        }

        protected override string ResourceName => "socios";

        public override IReadOnlyList<string> Columns => AllColumns;

        protected override IReadOnlyDictionary<string, string> SampleRow => new Dictionary<string, string>
        {
            [C.Identification] = "0912345678",
            [C.FirstName] = "Ana",
            [C.LastName] = "Pérez",
            [C.BirthDate] = "1995-04-21",
            [C.Address] = "Av. 9 de Octubre 123 y Malecón",
            [C.Phone] = "0991234567",
            [C.Email] = "ana.perez@ejemplo.com",
            [C.EmergencyContactName] = "María Pérez",
            [C.EmergencyContactPhone] = "0987654321"
        };

        protected override IReadOnlyDictionary<string, string> FieldByErrorKey => new Dictionary<string, string>
        {
            ["MemberAlreadyRegistered"] = C.Identification,
            ["MemberTooYoung"] = C.BirthDate,
            ["AddressLengthInvalid"] = C.Address,
            ["EmergencyPhoneEqualsPhone"] = C.EmergencyContactPhone,
            ["InvalidEmailAddress"] = C.Email
        };

        public virtual Task<ImportResultDto> ImportAsync(string fileName, long length, Stream content) =>
            RunAsync(fileName, length, content);

        public virtual byte[] GetTemplate(ImportFileFormat format) => BuildTemplate(format);

        protected override MemberImportRow Parse(ImportRow row)
        {
            var identificationText = Required(row, C.Identification, Identification.MaxLength);
            var identification = Field(C.Identification, () => Identification.Create(identificationText));
            var firstName = Required(row, C.FirstName, Member.MaxFirstNameLength);
            var lastName = Required(row, C.LastName, Member.MaxLastNameLength);
            var birthDateText = Required(row, C.BirthDate, 10);
            if (!DateOnly.TryParseExact(birthDateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var birthDate))
            {
                throw new ImportFieldException(C.BirthDate, L("Import.InvalidDate"));
            }

            var address = Required(row, C.Address, Member.MaxAddressLength);
            var phoneText = Required(row, C.Phone, 10);
            var phone = Field(C.Phone, () => MobilePhone.Create(phoneText));
            var email = Required(row, C.Email, EmailMaxLength);
            var contactName = Required(row, C.EmergencyContactName, EmergencyContact.MaxNameLength);
            var contactPhoneText = Required(row, C.EmergencyContactPhone, 10);
            var contactPhone = Field(C.EmergencyContactPhone, () => MobilePhone.Create(contactPhoneText));

            return new MemberImportRow(identification, new MemberDetails(
                firstName, lastName, birthDate, email, phone, address, EmergencyContact.Create(contactName, contactPhone)));
        }

        protected override IEnumerable<(string Field, string Value)> UniqueKeys(MemberImportRow data)
        {
            yield return (C.Identification, data.Identification.Value);
        }

        protected override Task ImportRowAsync(MemberImportRow data) =>
            _memberManager.RegisterAsync(data.Identification, data.Details);
    }
}
