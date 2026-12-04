using System.Threading.Tasks;
using Abp.Domain.Repositories;
using StarterKit.Project.App.Attention.AttentionStatuses.Dto;
using StarterKit.Project.App.Shared;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Dto;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Attention.AttentionStatuses
{
    /// <summary>Catálogo <c>attentionstatus</c> (Id entero + código). El código no se cambia después del alta.</summary>
    public class AttentionStatusAppService : CatalogAppServiceBase<AttentionStatus, int, AttentionStatusDto>, IAttentionStatusAppService
    {
        public AttentionStatusAppService(IRepository<AttentionStatus, int> repository)
            : base(repository)
        {
        }

        protected override string PermissionName => PermissionNames.Pages_Attention_AttentionStatuses;

        protected override AttentionStatus CreateEntity(CreateOrEditCatalogDto<int> input) =>
            AttentionStatus.Create(input.Code, input.Description);

        protected override async Task EnsureCodeIsFreeAsync(AttentionStatus entity)
        {
            if (await Repository.CountAsync(s => s.Code == entity.Code) > 0)
            {
                throw new BusinessRuleException("CatalogCodeAlreadyExists");
            }
        }
    }
}