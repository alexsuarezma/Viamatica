using System.Collections.Generic;

namespace StarterKit.Project.App.Dashboard.Dto
{
    public class UserIndicatorsDto
    {
        public int Total { get; set; }
        public int Active { get; set; }
        public int Inactive { get; set; }
        public int Pending { get; set; }
        public int Rejected { get; set; }
        public int Blocked { get; set; }
        public int LockedOut { get; set; }
        public int WithActiveSession { get; set; }
        public int WithoutActiveSession { get; set; }
        public List<RoleIndicatorDto> ByRole { get; set; } = new();
    }

    public class RoleIndicatorDto
    {
        public string RoleName { get; set; }
        public int Total { get; set; }
        public int Active { get; set; }
        public int Inactive { get; set; }
        public int Pending { get; set; }
        public int Rejected { get; set; }
        public int Blocked { get; set; }
        public int LockedOut { get; set; }
        public int WithActiveSession { get; set; }
    }

    public class DeskIndicatorDto
    {
        public int DeskId { get; set; }
        public string DeskName { get; set; }
        public bool IsActive { get; set; }
        public int AssignedAdvisors { get; set; }
        public bool HasOpenSession { get; set; }
        public int TicketsIssued { get; set; }
        public int TicketsAttended { get; set; }
        public int TicketsInProgress { get; set; }
        public int TicketsAnnulled { get; set; }
        public int TicketsPending { get; set; }
        public decimal? AvgWaitMinutes { get; set; }
        public decimal? AvgAttentionMinutes { get; set; }
        public List<AttentionTypeCountDto> ByAttentionType { get; set; } = new();
    }

    public class AttentionTypeCountDto
    {
        public string AttentionTypeId { get; set; }
        public int Count { get; set; }
    }

    public class StaffIndicatorsDto
    {
        public List<AdvisorIndicatorDto> Advisors { get; set; } = new();
        public List<SupervisorIndicatorDto> Supervisors { get; set; } = new();
    }

    public class AdvisorIndicatorDto
    {
        public long UserId { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string StatusId { get; set; }
        public string DeskName { get; set; }
        public bool HasActiveSession { get; set; }
        public int AttentionsCompleted { get; set; }
        public int AttentionsAnnulled { get; set; }
        public decimal? AvgAttentionMinutes { get; set; }
    }

    public class SupervisorIndicatorDto
    {
        public long UserId { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string StatusId { get; set; }
        public bool HasActiveSession { get; set; }
        public int TicketsIssued { get; set; }
        public int UsersCreated { get; set; }
        public int UsersPending { get; set; }
    }
}
