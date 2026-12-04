using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Security.Menus.Dto;

namespace StarterKit.Project.App.Security.Menus
{
    public interface IMenuAppService : IApplicationService
    {
        Task<ListResultDto<MenuItemDto>> GetMyMenu();
        Task<PagedResultDto<MenuDto>> GetAll(GetMenusInput input);
        Task<CreateOrEditMenuDto> GetForEdit(EntityDto<int> input);
        Task<MenuDto> CreateOrEdit(CreateOrEditMenuDto input);
        Task Delete(EntityDto<int> input);
        Task<RoleMenusDto> GetRoleMenus(EntityDto<int> input);
        Task SetRoleMenus(SetRoleMenusInput input);
    }
}
