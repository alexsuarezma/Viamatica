using System;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.ValueObjects;

namespace StarterKit.Project.App.Members.Members
{
    /// <summary>Contacto de emergencia del socio (owned type: <c>EmergencyContactName</c>, <c>EmergencyContactPhone</c>).</summary>
    public sealed record EmergencyContact
    {
        public const int MaxNameLength = 100;

        public string Name { get; }

        public MobilePhone Phone { get; }

        private EmergencyContact(string name, MobilePhone phone)
        {
            Name = name;
            Phone = phone;
        }

        public static EmergencyContact Create(string name, MobilePhone phone)
        {
            if (phone == null)
            {
                throw new ArgumentNullException(nameof(phone));
            }

            return new EmergencyContact(DomainGuard.RequiredText(name, nameof(name), MaxNameLength), phone);
        }
    }
}
