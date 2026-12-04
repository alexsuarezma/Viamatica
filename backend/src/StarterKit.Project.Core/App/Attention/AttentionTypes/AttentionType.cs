using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Attention.AttentionTypes
{
    /// <summary>Catálogo <c>attentiontype</c>. El Id (3 letras) es también el prefijo del código de turno.</summary>
    public class AttentionType : CatalogEntity<string>
    {
        public const int MaxDescriptionLengthValue = 100;

        protected override int MaxDescriptionLength => MaxDescriptionLengthValue;

        protected AttentionType()
        {
        }

        public static AttentionType Create(string id, string description, bool isSystem = false)
        {
            var type = new AttentionType { Id = DomainGuard.CatalogCode(id, nameof(id)) };
            type.Initialize(description, isSystem);
            return type;
        }
    }

    public static class AttentionTypeIds
    {
        public const string Enrollment = "INS";
        public const string Payment = "PAG";
        public const string PlanChange = "CPL";
        public const string PaymentMethodChange = "CFP";
        public const string Cancellation = "CAN";
    }
}
