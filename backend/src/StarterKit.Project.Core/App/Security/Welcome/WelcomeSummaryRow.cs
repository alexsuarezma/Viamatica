namespace StarterKit.Project.App.Security.Welcome
{
    /// <summary>Fila de <c>fn_welcome_summary</c>.</summary>
    public class WelcomeSummaryRow
    {
        /// <summary><see cref="WelcomeScopes"/>: ALL (Admin), SUPERVISOR, ADVISOR o NONE.</summary>
        public string Scope { get; set; }

        /// <summary>Turnos del día con al menos una atención finalizada, según el alcance (S-34).</summary>
        public int AttendedTicketsToday { get; set; }

        /// <summary>Admin: total de usuarios PEN. Supervisor: los PEN que él creó. Asesor: 0.</summary>
        public int PendingApprovalsCount { get; set; }

        /// <summary>Supervisor: sus usuarios rechazados en los últimos 7 días. Resto: 0.</summary>
        public int RecentRejectionsCount { get; set; }

        /// <summary>Asesor: punto asignado, si tiene.</summary>
        public int? AssignedDeskId { get; set; }

        public string AssignedDeskName { get; set; }
    }

    /// <summary>Valores de <see cref="WelcomeSummaryRow.Scope"/>.</summary>
    public static class WelcomeScopes
    {
        public const string All = "ALL";
        public const string Supervisor = "SUPERVISOR";
        public const string Advisor = "ADVISOR";
        public const string None = "NONE";
    }
}
