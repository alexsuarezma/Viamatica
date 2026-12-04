namespace StarterKit.Project.App.Dashboard
{
    /// <summary>Fila de <c>fn_dashboard_desk_indicators</c> (por punto). Estados del turno según S-29.</summary>
    public class DeskIndicatorRow
    {
        public int DeskId { get; set; }

        public string DeskName { get; set; }

        public bool IsActive { get; set; }

        /// <summary>Asesores asignados con estado ACT.</summary>
        public int AssignedAdvisors { get; set; }

        public bool HasOpenSession { get; set; }

        public int TicketsIssued { get; set; }

        public int TicketsAttended { get; set; }

        public int TicketsInProgress { get; set; }

        public int TicketsAnnulled { get; set; }

        public int TicketsPending { get; set; }

        public decimal? AvgWaitMinutes { get; set; }

        public decimal? AvgAttentionMinutes { get; set; }
    }
}
