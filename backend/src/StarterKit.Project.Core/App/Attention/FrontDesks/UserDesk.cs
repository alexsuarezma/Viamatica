using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Attention.FrontDesks
{
    /// <summary>
    /// Asignación de un asesor a un punto (<c>userdesk</c>). Hijo de <see cref="FrontDesk"/>: sólo se crea o quita desde la raíz.
    /// PK surrogada + único parcial <c>(UserId) WHERE NOT IsDeleted</c> (un punto por asesor).
    /// </summary>
    public class UserDesk : FullAuditedEntity<int>
    {
        public int DeskId { get; private set; }

        public long UserId { get; private set; }

        protected UserDesk()
        {
        }

        internal static UserDesk Create(int deskId, long userId)
        {
            return new UserDesk
            {
                DeskId = deskId,
                UserId = DomainGuard.PositiveId(userId, nameof(userId))
            };
        }
    }
}
