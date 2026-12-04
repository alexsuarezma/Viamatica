using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Security.UserStatuses
{
    /// <summary>Catálogo <c>userstatus</c>. Id de 3 letras (ACT, PEN, REC, INA, BLO).</summary>
    public class UserStatus : CatalogEntity<string>
    {
        public const int MaxDescriptionLengthValue = 50;

        protected override int MaxDescriptionLength => MaxDescriptionLengthValue;

        protected UserStatus()
        {
        }

        public static UserStatus Create(string id, string description, bool isSystem = false)
        {
            var status = new UserStatus { Id = DomainGuard.CatalogCode(id, nameof(id)) };
            status.Initialize(description, isSystem);
            return status;
        }
    }

    /// <summary>Códigos de estado de usuario. Sólo <see cref="Active"/> inicia sesión.</summary>
    public static class UserStatusIds
    {
        public const string Active = "ACT";
        public const string PendingApproval = "PEN";
        public const string Rejected = "REC";
        public const string Inactive = "INA";
        public const string Blocked = "BLO";
    }
}
