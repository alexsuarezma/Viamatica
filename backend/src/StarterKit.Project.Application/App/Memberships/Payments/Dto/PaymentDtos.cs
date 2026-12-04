using System;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;

namespace StarterKit.Project.App.Memberships.Payments.Dto
{
    public class GetPaymentsInput : PagedAndSortedResultRequestDto
    {
        public int? MemberId { get; set; }
        public int? MembershipId { get; set; }
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
    }

    public class PaymentDto : EntityDto<int>
    {
        public int MemberId { get; set; }
        public string MemberFullName { get; set; }
        public int MembershipId { get; set; }
        public string PlanName { get; set; }
        public int PaymentMethodId { get; set; }
        public string PaymentMethodDescription { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string CreatorUserName { get; set; }
    }

    public class CreatePaymentInput
    {
        public int MemberId { get; set; }

        [Range(0.01, 99_999_999.99)]
        public decimal Amount { get; set; }

        public int? PaymentMethodId { get; set; }
    }
}
