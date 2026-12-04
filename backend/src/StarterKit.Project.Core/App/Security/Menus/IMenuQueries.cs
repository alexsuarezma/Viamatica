using System.Collections.Generic;
using System.Threading.Tasks;

namespace StarterKit.Project.App.Security.Menus
{
    /// <summary>
    /// Puerto: ítems de menú visibles para un usuario (los de sus roles más sus ancestros), lista plana ordenada
    /// por padre y orden. La implementación (<c>SqlMenuQueries</c>) llama a <c>fn_menu_by_user</c>.
    /// El AppService arma el árbol y filtra por <see cref="MenuItemRow.PermissionName"/>.
    /// </summary>
    public interface IMenuQueries
    {
        Task<IReadOnlyList<MenuItemRow>> GetByUserAsync(long userId);
    }
}
