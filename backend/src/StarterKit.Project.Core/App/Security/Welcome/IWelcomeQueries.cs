using System;
using System.Threading.Tasks;

namespace StarterKit.Project.App.Security.Welcome
{
    /// <summary>
    /// Puerto: conteos de la bienvenida según el rol del usuario (S-34, S-54). La implementación
    /// (<c>SqlWelcomeQueries</c>) llama a <c>fn_welcome_summary</c>. Devuelve <c>null</c> si el usuario no existe.
    /// </summary>
    public interface IWelcomeQueries
    {
        Task<WelcomeSummaryRow> GetSummaryAsync(long userId, DateOnly businessDate);
    }
}
