using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;
using Abp.Auditing;
using StarterKit.Project.App.Shared.Dto;
using StarterKit.Project.Authorization.Users;

namespace StarterKit.Project.App.Security.Users.Dto
{
    public class GetUsersInput : PagedFilterInput
    {
        [StringLength(3)]
        public string StatusId { get; set; }

        public string RoleName { get; set; }

        public bool? IsLockedOut { get; set; }
    }

    public class UserListDto : EntityDto<long>
    {
        public string UserName { get; set; }
        public string Name { get; set; }
        public string Surname { get; set; }
        public string FullName { get; set; }

        [DisableAuditing]
        public string EmailAddress { get; set; }

        [DisableAuditing]
        public string Identification { get; set; }

        public string RoleName { get; set; }
        public string StatusId { get; set; }
        public string StatusDescription { get; set; }
        public bool IsActive { get; set; }
        public bool IsLockedOut { get; set; }
        public bool HasActiveSession { get; set; }
        public long? CreatorUserId { get; set; }
        public string CreatorUserName { get; set; }
        public DateTime CreationTime { get; set; }
        public string ApproverUserName { get; set; }
        public DateTime? ApprovalTime { get; set; }
        public string RejectionReason { get; set; }
        public DateTime? LastLoginTime { get; set; }
    }

    public class CreateOrEditUserDto : EntityDto<long?>
    {
        [Required]
        [StringLength(UserValidationRules.UserNameMaxLength, MinimumLength = UserValidationRules.UserNameMinLength)]
        public string UserName { get; set; }

        [Required]
        [StringLength(64)]
        public string Name { get; set; }

        [Required]
        [StringLength(64)]
        public string Surname { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(256)]
        [DisableAuditing]
        public string EmailAddress { get; set; }

        [Required]
        [StringLength(13, MinimumLength = 10)]
        [DisableAuditing]
        public string Identification { get; set; }

        [Required]
        public string RoleName { get; set; }

        /// <summary>Obligatoria al crear; al editar, si viene, se restablece.</summary>
        [StringLength(UserValidationRules.PasswordMaxLength)]
        [DisableAuditing]
        public string Password { get; set; }
    }

    public class GetUserForEditOutput
    {
        public CreateOrEditUserDto User { get; set; }
        public string StatusId { get; set; }
        public List<RoleLookupDto> AssignableRoles { get; set; }
    }

    public class RejectUserInput : EntityDto<long>
    {
        [Required]
        [StringLength(User.MaxRejectionReasonLength, MinimumLength = 1)]
        public string Reason { get; set; }
    }

    public class ChangeUserStatusInput : EntityDto<long>
    {
        [Required]
        [StringLength(3)]
        public string StatusId { get; set; }
    }

    public class RoleLookupDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }
    }
}
