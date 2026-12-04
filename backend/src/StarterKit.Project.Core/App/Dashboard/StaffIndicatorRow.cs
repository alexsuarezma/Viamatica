namespace StarterKit.Project.App.Dashboard
{
    /// <summary>
    /// Fila de <c>fn_dashboard_staff_indicators</c> (por Supervisor o Asesor). Las columnas que no aplican al rol
    /// vienen en 0 o <c>null</c>.
    /// </summary>
    public class StaffIndicatorRow
    {
        public long UserId { get; set; }

        public string UserName { get; set; }

        public string FullName { get; set; }

        public string RoleName { get; set; }

        public string StatusId { get; set; }

        /// <summary>Asesor: punto asignado.</summary>
        public int? DeskId { get; set; }

        public string DeskName { get; set; }

        public bool HasActiveSession { get; set; }

        /// <summary>Supervisor: turnos emitidos en el rango.</summary>
        public int TicketsIssued { get; set; }

        /// <summary>Supervisor: usuarios creados en el rango.</summary>
        public int UsersCreated { get; set; }

        /// <summary>Supervisor: sus usuarios PEN actuales.</summary>
        public int UsersPending { get; set; }

        /// <summary>Asesor: atenciones FIN en el rango.</summary>
        public int AttentionsCompleted { get; set; }

        /// <summary>Asesor: atenciones ANU en el rango.</summary>
        public int AttentionsAnnulled { get; set; }

        public decimal? AvgAttentionMinutes { get; set; }
    }
}
