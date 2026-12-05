using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Security.Menus.Dto;

namespace StarterKit.Project.App.Security.Menus
{
    /// <summary>Menú lateral del usuario. El menú se define sólo por seed (<c>MenuCreator</c>); no hay mantenimiento por API.</summary>
    public interface IMenuAppService : IApplicationService
    {
        Task<ListResultDto<MenuItemDto>> GetMyMenu();
    }
}
