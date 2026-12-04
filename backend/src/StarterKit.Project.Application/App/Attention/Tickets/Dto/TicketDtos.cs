using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Attention.Tickets;

namespace StarterKit.Project.App.Attention.Tickets.Dto
{
    /// <summary>Estado derivado del turno (S-29) tal como lo ve la API.</summary>
    public static class TicketStatusCodes
    {
        public const string Pending = "PENDING";
        public const string InProgress = "IN_PROGRESS";
        public const string Finished = "FINISHED";
        public const string Annulled = "ANNULLED";

        public static string From(TicketStatus status) => status switch
        {
            TicketStatus.Pending => Pending,
            TicketStatus.InProgress => InProgress,
            TicketStatus.Annulled => Annulled,
            _ => Finished
        };
    }

    public class IssueTicketInput
    {
        [Required]
        [StringLength(3, MinimumLength = 3)]
        public string AttentionTypeId { get; set; }

        public int DeskId { get; set; }
    }

    public class GetTodayBoardInput
    {
        public int? DeskId { get; set; }

        /// <summary>PENDING, IN_PROGRESS, FINISHED o ANNULLED.</summary>
        public string Status { get; set; }

        public bool OnlyMine { get; set; }
    }

    public class GetTicketsInput : PagedAndSortedResultRequestDto
    {
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
        public int? DeskId { get; set; }
        public string AttentionTypeId { get; set; }
        public string Code { get; set; }
        public long? SupervisorUserId { get; set; }
    }

    public class TicketDto : EntityDto<int>
    {
        public string Code { get; set; }
        public DateOnly BusinessDate { get; set; }
        public DateTime IssuedTime { get; set; }
        public string AttentionTypeId { get; set; }
        public string AttentionTypeDescription { get; set; }
        public int DeskId { get; set; }
        public string DeskName { get; set; }
        public long SupervisorUserId { get; set; }
        public string SupervisorName { get; set; }
        public string Status { get; set; }
        public string AdvisorName { get; set; }
        public string MemberFullName { get; set; }
    }

    public class TicketDetailDto : TicketDto
    {
        public List<AttentionDto> Attentions { get; set; } = new();
    }

    public class ReassignTicketInput
    {
        public int TicketId { get; set; }
        public int DeskId { get; set; }
    }

    public class AnnulTicketInput
    {
        public int TicketId { get; set; }

        [Required]
        [StringLength(Attention.MaxAnnulmentReasonLength, MinimumLength = 1)]
        public string Reason { get; set; }
    }

    // Attention

    public class AttentionDto : EntityDto<int>
    {
        public int TicketId { get; set; }
        public string TicketCode { get; set; }
        public string AttentionTypeId { get; set; }
        public string AttentionTypeDescription { get; set; }
        public int StatusId { get; set; }
        public string StatusCode { get; set; }
        public string StatusDescription { get; set; }
        public int? MemberId { get; set; }
        public string MemberFullName { get; set; }
        public long? AdvisorUserId { get; set; }
        public string AdvisorName { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string AnnulmentReason { get; set; }
    }

    public class QueueItemDto
    {
        public int TicketId { get; set; }
        public string Code { get; set; }
        public string AttentionTypeId { get; set; }
        public string AttentionTypeDescription { get; set; }
        public DateTime IssuedTime { get; set; }
        public int WaitingMinutes { get; set; }
    }

    public class GetAttentionsInput : PagedAndSortedResultRequestDto
    {
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
        public int? MemberId { get; set; }
        public int? StatusId { get; set; }
        public string AttentionTypeId { get; set; }
    }

    public class StartAttentionInput
    {
        public int TicketId { get; set; }
    }

    public class IdentifyMemberInput
    {
        public int AttentionId { get; set; }
        public int MemberId { get; set; }
    }

    public class AddProcessInput
    {
        public int TicketId { get; set; }

        [Required]
        [StringLength(3, MinimumLength = 3)]
        public string AttentionTypeId { get; set; }
    }

    public class AnnulAttentionInput
    {
        public int AttentionId { get; set; }

        [Required]
        [StringLength(Attention.MaxAnnulmentReasonLength, MinimumLength = 1)]
        public string Reason { get; set; }
    }
}
