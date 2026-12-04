using System.Collections.Generic;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Memberships.MembershipStatuses
{
    /// <summary>Catálogo <c>membershipstatus</c>. Id de 3 letras (ACT, CPL, REE, CAN, VEN).</summary>
    public class MembershipStatus : CatalogEntity<string>
    {
        public const int MaxDescriptionLengthValue = 50;

        protected override int MaxDescriptionLength => MaxDescriptionLengthValue;

        protected MembershipStatus()
        {
        }

        public static MembershipStatus Create(string id, string description, bool isSystem = false)
        {
            var status = new MembershipStatus { Id = DomainGuard.CatalogCode(id, nameof(id)) };
            status.Initialize(description, isSystem);
            return status;
        }
    }

    public static class MembershipStatusIds
    {
        public const string Active = "ACT";
        public const string PlanChange = "CPL";
        public const string Replaced = "REE";
        public const string Cancelled = "CAN";
        public const string Expired = "VEN";

        /// <summary>Estados "vigentes": un socio tiene como máximo una membresía en ellos (S-41).</summary>
        public static readonly IReadOnlyCollection<string> Current = new[] { Active, PlanChange };

        public static bool IsCurrent(string statusId) => statusId is Active or PlanChange;
    }
}
