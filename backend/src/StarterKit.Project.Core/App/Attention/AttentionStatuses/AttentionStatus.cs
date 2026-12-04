using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Attention.AttentionStatuses
{
    /// <summary>Catálogo <c>attentionstatus</c>. Id entero (como el enunciado) más un <see cref="Code"/> legible.</summary>
    public class AttentionStatus : CatalogEntity<int>
    {
        public const int MaxDescriptionLengthValue = 30;

        protected override int MaxDescriptionLength => MaxDescriptionLengthValue;

        public string Code { get; private set; }

        protected AttentionStatus()
        {
        }

        /// <summary>Registro nuevo (Id generado por la BD).</summary>
        public static AttentionStatus Create(string code, string description)
        {
            return Build(0, code, description, isSystem: false);
        }

        /// <summary>Registro de sistema con Id fijo (semilla).</summary>
        public static AttentionStatus CreateSystem(int id, string code, string description)
        {
            if (id <= 0)
            {
                throw new System.ArgumentOutOfRangeException(nameof(id));
            }

            return Build(id, code, description, isSystem: true);
        }

        private static AttentionStatus Build(int id, string code, string description, bool isSystem)
        {
            var status = new AttentionStatus { Id = id, Code = DomainGuard.CatalogCode(code, nameof(code)) };
            status.Initialize(description, isSystem);
            return status;
        }
    }

    public static class AttentionStatusIds
    {
        public const int Pending = 1;
        public const int InProgress = 2;
        public const int Finished = 3;
        public const int Annulled = 4;
    }

    public static class AttentionStatusCodes
    {
        public const string Pending = "PEN";
        public const string InProgress = "ATE";
        public const string Finished = "FIN";
        public const string Annulled = "ANU";
    }
}
