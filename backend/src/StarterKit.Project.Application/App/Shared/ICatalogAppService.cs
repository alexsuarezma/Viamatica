using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Shared
{
    public interface ICatalogAppService<TKey, TDto> : IApplicationService
        where TDto : CatalogDto<TKey>
    {
        Task<PagedResultDto<TDto>> GetAll(GetCatalogInput input);
        Task<TDto> GetForEdit(EntityDto<TKey> input);
        Task<TDto> CreateOrEdit(CreateOrEditCatalogDto<TKey> input);
        Task Delete(EntityDto<TKey> input);
        Task<ListResultDto<LookupDto<TKey>>> GetLookup();
    }
}
