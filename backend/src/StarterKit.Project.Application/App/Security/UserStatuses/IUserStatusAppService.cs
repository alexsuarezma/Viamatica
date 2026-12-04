using StarterKit.Project.App.Shared;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Security.UserStatuses
{
    public interface IUserStatusAppService : ICatalogAppService<string, CatalogDto<string>>
    {
    }
}