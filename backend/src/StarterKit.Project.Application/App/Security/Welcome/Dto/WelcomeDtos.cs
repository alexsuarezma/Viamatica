using System;
using System.Collections.Generic;
using Abp.Auditing;

namespace StarterKit.Project.App.Security.Welcome.Dto
{
    public class WelcomeSummaryDto
    {
        public WelcomeUserDto User { get; set; }
        public DateOnly BusinessDate { get; set; }
        public string Scope { get; set; }
        public int AttendedTicketsToday { get; set; }
        public AssignedDeskDto AssignedDesk { get; set; }
        public List<PendingUserDto> PendingApprovals { get; set; } = new();
        public List<PendingUserDto> RecentRejections { get; set; } = new();
        public int PendingApprovalsCount { get; set; }
    }

    public class WelcomeUserDto
    {
        public long Id { get; set; }
        public string UserName { get; set; }
        public string Name { get; set; }
        public string Surname { get; set; }
        public string FullName { get; set; }

        [DisableAuditing]
        public string EmailAddress { get; set; }

        public string RoleName { get; set; }
        public string StatusDescription { get; set; }
        public DateTime? LastLoginTime { get; set; }
        public DateTime CreationTime { get; set; }
    }

    public class AssignedDeskDto
    {
        public int DeskId { get; set; }
        public string DeskName { get; set; }
    }

    public class PendingUserDto
    {
        public long Id { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string RoleName { get; set; }
        public string StatusId { get; set; }
        public DateTime CreationTime { get; set; }
        public string RejectionReason { get; set; }
    }
}
