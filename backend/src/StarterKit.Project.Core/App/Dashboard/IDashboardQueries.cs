using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace StarterKit.Project.App.Dashboard
{
    /// <summary>
    /// Puerto: indicadores del dashboard. La implementación (<c>SqlDashboardQueries</c>) llama a las funciones
    /// <c>fn_dashboard_*</c>. Las fechas son de negocio (rango inclusivo, S-53); <paramref name="utcNow"/> es UTC.
    /// </summary>
    public interface IDashboardQueries
    {
        /// <summary>Una fila por rol (Admin, Supervisor, Asesor).</summary>
        Task<IReadOnlyList<UserIndicatorRow>> GetUserIndicatorsAsync(DateTime utcNow);

        /// <summary>Una fila por punto de atención no borrado.</summary>
        Task<IReadOnlyList<DeskIndicatorRow>> GetDeskIndicatorsAsync(DateOnly from, DateOnly to);

        /// <summary>Una fila por usuario Supervisor o Asesor no borrado.</summary>
        Task<IReadOnlyList<StaffIndicatorRow>> GetStaffIndicatorsAsync(DateOnly from, DateOnly to);
    }
}
