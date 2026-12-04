namespace StarterKit.Project.App.Shared.Data
{
    /// <summary>Nombres de funciones/procedimientos PostgreSQL. Cada constante corresponde a un script en backend/db/StoreProcedure.</summary>
    public static class StoredProcedureNames
    {
        /// <summary>00_fn_health_check.sql: hora y versión del servidor (prueba del pipeline).</summary>
        public const string HealthCheck = "fn_health_check";

        /// <summary>01_fn_ticket_next_code.sql: siguiente código AAA9999 por tipo de atención y fecha de negocio.</summary>
        public const string TicketNextCode = "fn_ticket_next_code";

        /// <summary>02_fn_menu_by_user.sql: ítems de menú de los roles del usuario más sus ancestros.</summary>
        public const string MenuByUser = "fn_menu_by_user";

        /// <summary>03_fn_welcome_summary.sql: conteos de la bienvenida según el rol.</summary>
        public const string WelcomeSummary = "fn_welcome_summary";

        /// <summary>04_fn_dashboard_user_indicators.sql: indicadores de usuarios por rol.</summary>
        public const string DashboardUserIndicators = "fn_dashboard_user_indicators";

        /// <summary>05_fn_dashboard_desk_indicators.sql: indicadores por punto de atención en un rango de fechas.</summary>
        public const string DashboardDeskIndicators = "fn_dashboard_desk_indicators";

        /// <summary>06_fn_dashboard_staff_indicators.sql: indicadores por supervisor y asesor en un rango de fechas.</summary>
        public const string DashboardStaffIndicators = "fn_dashboard_staff_indicators";

        /// <summary>07_sp_close_stale_desk_sessions.sql (PROCEDURE): cierra sesiones de punto abandonadas.</summary>
        public const string CloseStaleDeskSessions = "sp_close_stale_desk_sessions";
    }
}
