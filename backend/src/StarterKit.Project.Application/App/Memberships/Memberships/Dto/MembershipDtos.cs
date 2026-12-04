using System;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Members.Members.Dto;
using StarterKit.Project.App.Memberships.Memberships;

namespace StarterKit.Project.App.Memberships.Memberships.Dto
{
    public class GetMembershipsInput : PagedAndSortedResultRequestDto
    {
        public int? MemberId { get; set; }
        public string StatusId { get; set; }
        public int? PlanId { get; set; }
    }

    public class MembershipDto : EntityDto<int>
    {
        public int MemberId { get; set; }
        public string MemberFullName { get; set; }
        public int PlanId { get; set; }
        public string PlanName { get; set; }
        public string StatusId { get; set; }
        public string StatusDescription { get; set; }
        public int PaymentMethodId { get; set; }
        public string PaymentMethodDescription { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public int? PreviousMembershipId { get; set; }
        public DateOnly? CancellationDate { get; set; }
        public string CancellationReason { get; set; }
        public bool IsCurrent { get; set; }
        public bool IsExpired { get; set; }
    }

    public class PaymentMethodChangeDto : EntityDto<int>
    {
        public int MembershipId { get; set; }
        public string PreviousPaymentMethodDescription { get; set; }
        public string NewPaymentMethodDescription { get; set; }
        public long ChangedByUserId { get; set; }
        public string ChangedByUserName { get; set; }
        public DateTime ChangeTime { get; set; }
    }

    /// <summary>Exactamente uno de <see cref="MemberId"/> (socio existente) o <see cref="Member"/> (socio nuevo), S-42.</summary>
    public class EnrollInput
    {
        public int? MemberId { get; set; }
        public CreateOrEditMemberDto Member { get; set; }
        public int PlanId { get; set; }
        public int PaymentMethodId { get; set; }
    }

    public class EnrollOutput
    {
        public int MemberId { get; set; }
        public MembershipDto Membership { get; set; }
        public int PaymentId { get; set; }
    }

    public class ChangePlanInput
    {
        public int MembershipId { get; set; }
        public int NewPlanId { get; set; }
    }

    public class ChangePaymentMethodInput
    {
        public int MembershipId { get; set; }
        public int PaymentMethodId { get; set; }
    }

    public class CancelMembershipInput
    {
        public int MembershipId { get; set; }

        [StringLength(Membership.MaxCancellationReasonLength)]
        public string Reason { get; set; }
    }
}
