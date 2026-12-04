namespace StarterKit.Project.App.Dashboard
{
    /// <summary>Fila de <c>fn_dashboard_user_indicators</c> (por rol).</summary>
    public class UserIndicatorRow
    {
        public string RoleName { get; set; }

        public int Total { get; set; }

        public int Active { get; set; }

        public int Inactive { get; set; }

        public int Pending { get; set; }

        public int Rejected { get; set; }

        public int Blocked { get; set; }

        /// <summary>Con lockout temporal de ABP vigente.</summary>
        public int LockedOut { get; set; }

        public int WithSession { get; set; }

        public int WithoutSession { get; set; }
    }
}
