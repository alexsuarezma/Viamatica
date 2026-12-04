using Abp.Domain.Repositories;
using StarterKit.Project.App.Shared;
using StarterKit.Project.App.Shared.Dto;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Security.UserStatuses
{
    /// <summary>Catálogo <c>UserStatus</c>: CRUD del Admin y lookup para autenticados.</summary>
    public class UserStatusAppService : CatalogAppServiceBase<UserStatus, string, CatalogDto<string>>, IUserStatusAppService
    {
        public UserStatusAppService(IRepository<UserStatus, string> repository)
            : base(repository)
        {
        }

        protected override string PermissionName => PermissionNames.Pages_Security_UserStatuses;

        protected override UserStatus CreateEntity(CreateOrEditCatalogDto<string> input) => UserStatus.Create(input.Id, input.Description);
    }
}