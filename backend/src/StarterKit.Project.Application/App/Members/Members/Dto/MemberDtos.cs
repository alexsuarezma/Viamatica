using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;
using Abp.Auditing;
using StarterKit.Project.App.Attention.Tickets.Dto;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Memberships.Memberships.Dto;
using StarterKit.Project.App.Memberships.Payments.Dto;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Members.Members.Dto
{
    public class GetMembersInput : PagedFilterInput
    {
        public bool? IsActive { get; set; }
    }

    public class CreateOrEditMemberDto : EntityDto<int?>
    {
        [Required]
        [StringLength(Member.MaxFirstNameLength, MinimumLength = 1)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(Member.MaxLastNameLength, MinimumLength = 1)]
        public string LastName { get; set; }

        /// <summary>Se ignora al editar (S-36).</summary>
        [StringLength(13)]
        [DisableAuditing]
        public string Identification { get; set; }

        public DateOnly BirthDate { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(120)]
        [DisableAuditing]
        public string Email { get; set; }

        [Required]
        [StringLength(10)]
        [DisableAuditing]
        public string Phone { get; set; }

        [Required]
        [StringLength(Member.MaxAddressLength)]
        public string Address { get; set; }

        [Required]
        [StringLength(EmergencyContact.MaxNameLength, MinimumLength = 1)]
        [DisableAuditing]
        public string EmergencyContactName { get; set; }

        [Required]
        [StringLength(10)]
        [DisableAuditing]
        public string EmergencyContactPhone { get; set; }
    }

    public class MemberDto : CreateOrEditMemberDto
    {
        public string FullName { get; set; }
        public DateOnly RegistrationDate { get; set; }
        public bool IsActive { get; set; }
        public MembershipDto CurrentMembership { get; set; }
    }

    public class MemberListDto : EntityDto<int>
    {
        public string FullName { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }

        [DisableAuditing]
        public string Identification { get; set; }

        [DisableAuditing]
        public string Email { get; set; }

        [DisableAuditing]
        public string Phone { get; set; }

        public bool IsActive { get; set; }
        public string CurrentPlanName { get; set; }
        public string CurrentMembershipStatusId { get; set; }
        public DateOnly? CurrentMembershipEndDate { get; set; }
    }

    public class GetByIdentificationInput
    {
        [Required]
        [StringLength(13)]
        [DisableAuditing]
        public string Identification { get; set; }
    }

    public class ChangeMemberStatusInput : EntityDto<int>
    {
        public bool IsActive { get; set; }
    }

    public class MemberHistoryDto
    {
        public MemberDto Member { get; set; }
        public List<MembershipDto> Memberships { get; set; } = new();
        public List<PaymentDto> Payments { get; set; } = new();
        public List<PaymentMethodChangeDto> PaymentMethodChanges { get; set; } = new();
        public List<AttentionDto> Attentions { get; set; } = new();
    }
}
