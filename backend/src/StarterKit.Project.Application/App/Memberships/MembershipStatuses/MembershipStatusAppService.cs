using Abp.Domain.Repositories;
using StarterKit.Project.App.Shared;
using StarterKit.Project.App.Shared.Dto;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Memberships.MembershipStatuses
{
    /// <summary>Catálogo <c>MembershipStatus</c>: CRUD del Admin y lookup para autenticados.</summary>
    public class MembershipStatusAppService : CatalogAppServiceBase<MembershipStatus, string, CatalogDto<string>>, IMembershipStatusAppService
    {
        public MembershipStatusAppService(IRepository<MembershipStatus, string> repository)
            : base(repository)
        {
        }

        protected override string PermissionName => PermissionNames.Pages_Memberships_MembershipStatuses;

        protected override MembershipStatus CreateEntity(CreateOrEditCatalogDto<string> input) => MembershipStatus.Create(input.Id, input.Description);
    }
}