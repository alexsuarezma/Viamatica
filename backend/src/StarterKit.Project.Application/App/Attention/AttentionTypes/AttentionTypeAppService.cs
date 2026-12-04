using Abp.Domain.Repositories;
using StarterKit.Project.App.Shared;
using StarterKit.Project.App.Shared.Dto;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Attention.AttentionTypes
{
    /// <summary>Catálogo <c>AttentionType</c>: CRUD del Admin y lookup para autenticados.</summary>
    public class AttentionTypeAppService : CatalogAppServiceBase<AttentionType, string, CatalogDto<string>>, IAttentionTypeAppService
    {
        public AttentionTypeAppService(IRepository<AttentionType, string> repository)
            : base(repository)
        {
        }

        protected override string PermissionName => PermissionNames.Pages_Attention_AttentionTypes;

        protected override AttentionType CreateEntity(CreateOrEditCatalogDto<string> input) => AttentionType.Create(input.Id, input.Description);
    }
}