using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Attention.FrontDesks;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Attention.FrontDesks.Dto
{
    public class GetFrontDesksInput : PagedFilterInput
    {
        public bool? IsActive { get; set; }
    }

    public class FrontDeskDto : EntityDto<int>
    {
        public string Name { get; set; }
        public bool IsActive { get; set; }
        public int AssignedAdvisorsCount { get; set; }
        public bool HasOpenSession { get; set; }
    }

    public class CreateOrEditFrontDeskDto : EntityDto<int?>
    {
        [Required]
        [StringLength(FrontDesk.MaxNameLength, MinimumLength = 1)]
        public string Name { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class ChangeFrontDeskStatusInput : EntityDto<int>
    {
        public bool IsActive { get; set; }
    }

    public class GetFrontDeskLookupInput
    {
        public bool OnlyActive { get; set; } = true;
    }

    // DeskAssignment (tabla userdesk)

    public class DeskBoardItemDto
    {
        public int DeskId { get; set; }
        public string DeskName { get; set; }
        public bool IsActive { get; set; }
        public List<DeskAdvisorDto> Advisors { get; set; } = new();
        public OpenDeskSessionDto OpenSession { get; set; }
    }

    public class DeskAdvisorDto
    {
        public long UserId { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string StatusId { get; set; }
        public bool HasOpenSession { get; set; }
    }

    public class OpenDeskSessionDto
    {
        public int DeskSessionId { get; set; }
        public long UserId { get; set; }
        public string UserName { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime LastHeartbeatTime { get; set; }
    }

    public class GetDeskAssignmentsInput : PagedAndSortedResultRequestDto
    {
        public int? DeskId { get; set; }
        public long? UserId { get; set; }
    }

    public class DeskAssignmentDto : EntityDto<int>
    {
        public int DeskId { get; set; }
        public string DeskName { get; set; }
        public long UserId { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public DateTime CreationTime { get; set; }
        public string CreatorUserName { get; set; }
    }

    public class AdvisorLookupDto
    {
        public long UserId { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
    }

    public class AssignAdvisorInput
    {
        public int DeskId { get; set; }
        public long UserId { get; set; }
    }
}
