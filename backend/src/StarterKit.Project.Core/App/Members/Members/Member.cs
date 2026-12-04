using System;
using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.Validation;

namespace StarterKit.Project.App.Members.Members
{
    /// <summary>
    /// Socio del gimnasio (<c>member</c>). No inicia sesión. La identificación es única también entre borrados e inmutable (S-36);
    /// la unicidad la valida <c>MemberManager</c>. Edad mínima 16 a la fecha de registro (S-37).
    /// </summary>
    public class Member : FullAuditedEntity<int>
    {
        public const int MinAge = 16;
        public const int MaxFirstNameLength = 50;
        public const int MaxLastNameLength = 50;
        public const int MinAddressLength = 15;
        public const int MaxAddressLength = 120;
        public const int MaxEmailLength = 256; // texto plano; la columna cifrada es más larga (ADR-002)

        public string FirstName { get; private set; }

        public string LastName { get; private set; }

        public Identification Identification { get; private set; }

        public DateOnly BirthDate { get; private set; }

        public string Email { get; private set; }

        public MobilePhone Phone { get; private set; }

        public string Address { get; private set; }

        public EmergencyContact EmergencyContact { get; private set; }

        /// <summary>Fecha de negocio del alta; referencia para la edad mínima.</summary>
        public DateOnly RegistrationDate { get; private set; }

        public bool IsActive { get; private set; }

        protected Member()
        {
        }

        public static Member Register(
            string firstName,
            string lastName,
            Identification identification,
            DateOnly birthDate,
            string email,
            MobilePhone phone,
            string address,
            EmergencyContact emergencyContact,
            DateOnly today)
        {
            var member = new Member
            {
                Identification = identification ?? throw new ArgumentNullException(nameof(identification)),
                RegistrationDate = today,
                IsActive = true
            };
            member.UpdateDetails(firstName, lastName, birthDate, email, phone, address, emergencyContact);
            return member;
        }

        /// <summary>Edita los datos del socio; la identificación no cambia.</summary>
        public void UpdateDetails(
            string firstName,
            string lastName,
            DateOnly birthDate,
            string email,
            MobilePhone phone,
            string address,
            EmergencyContact emergencyContact)
        {
            if (phone == null)
            {
                throw new ArgumentNullException(nameof(phone));
            }

            if (emergencyContact == null)
            {
                throw new ArgumentNullException(nameof(emergencyContact));
            }

            EnsureMinimumAge(birthDate, RegistrationDate);

            var trimmedAddress = address?.Trim();
            if (trimmedAddress == null || trimmedAddress.Length < MinAddressLength || trimmedAddress.Length > MaxAddressLength)
            {
                throw new BusinessRuleException("AddressLengthInvalid", MinAddressLength, MaxAddressLength);
            }

            if (emergencyContact.Phone == phone)
            {
                throw new BusinessRuleException("EmergencyPhoneEqualsPhone");
            }

            var normalizedEmail = email?.Trim().ToLowerInvariant();
            if (!ValidationHelper.IsEmail(normalizedEmail) || normalizedEmail.Length > MaxEmailLength)
            {
                throw new BusinessRuleException("InvalidEmailAddress");
            }

            var validFirstName = DomainGuard.RequiredText(firstName, nameof(firstName), MaxFirstNameLength);
            var validLastName = DomainGuard.RequiredText(lastName, nameof(lastName), MaxLastNameLength);

            // Todo validado: recién ahora se modifica la entidad (sin estados a medias).
            FirstName = validFirstName;
            LastName = validLastName;
            BirthDate = birthDate;
            Email = normalizedEmail;
            Phone = phone;
            Address = trimmedAddress;
            EmergencyContact = emergencyContact;
        }

        /// <summary>
        /// Registro de una identificación que pertenecía a un socio eliminado: se restaura el mismo registro con los datos nuevos
        /// y la fecha de registro de hoy (S-36).
        /// </summary>
        public void Restore(
            string firstName,
            string lastName,
            DateOnly birthDate,
            string email,
            MobilePhone phone,
            string address,
            EmergencyContact emergencyContact,
            DateOnly today)
        {
            if (!IsDeleted)
            {
                throw new InvalidOperationException("Sólo se restaura un socio eliminado.");
            }

            var previousRegistrationDate = RegistrationDate;
            RegistrationDate = today;
            try
            {
                UpdateDetails(firstName, lastName, birthDate, email, phone, address, emergencyContact);
            }
            catch
            {
                RegistrationDate = previousRegistrationDate;
                throw;
            }

            IsDeleted = false;
            DeletionTime = null;
            DeleterUserId = null;
            IsActive = true;
        }

        public void Activate() => IsActive = true;

        public void Deactivate() => IsActive = false;

        /// <summary>
        /// Edad cumplida en años a una fecha. Quien nace un 29 de febrero cumple años el 1 de marzo en años no bisiestos
        /// (criterio conservador para la edad mínima).
        /// </summary>
        public static int AgeAt(DateOnly birthDate, DateOnly date)
        {
            var age = date.Year - birthDate.Year;
            if (date.Month < birthDate.Month || (date.Month == birthDate.Month && date.Day < birthDate.Day))
            {
                age--;
            }

            return age;
        }

        private static void EnsureMinimumAge(DateOnly birthDate, DateOnly referenceDate)
        {
            if (AgeAt(birthDate, referenceDate) < MinAge)
            {
                throw new BusinessRuleException("MemberTooYoung", MinAge);
            }
        }
    }
}
