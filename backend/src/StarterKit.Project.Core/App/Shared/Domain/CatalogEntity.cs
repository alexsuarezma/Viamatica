using Abp.Domain.Entities.Auditing;

namespace StarterKit.Project.App.Shared.Domain
{
    public static class CatalogConsts
    {
        public const int CodeLength = 3;

        /// <summary>Sólo ASCII (no <c>\d</c> ni clases Unicode): igual en .NET, PostgreSQL y el front.</summary>
        public const string CodeRegex = "^[A-Z]{3}$";
    }

    /// <summary>
    /// Base de los catálogos (estados, tipos, formas de pago). Los registros sembrados son de sistema (<see cref="IsSystem"/>):
    /// se puede cambiar su descripción, pero no su código ni eliminarlos (S-50).
    /// </summary>
    public abstract class CatalogEntity<TKey> : FullAuditedEntity<TKey>
    {
        public string Description { get; private set; }

        public bool IsSystem { get; private set; }

        protected abstract int MaxDescriptionLength { get; }

        public virtual void Rename(string description)
        {
            Description = DomainGuard.RequiredText(description, nameof(description), MaxDescriptionLength);
        }

        /// <summary>Lanza <c>SystemCatalogItemCannotBeDeleted</c> si el registro es de sistema.</summary>
        public void EnsureDeletable()
        {
            if (IsSystem)
            {
                throw new BusinessRuleException("SystemCatalogItemCannotBeDeleted");
            }
        }

        protected void Initialize(string description, bool isSystem)
        {
            Rename(description);
            IsSystem = isSystem;
        }
    }
}
