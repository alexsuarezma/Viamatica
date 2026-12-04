using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;
using StarterKit.Project.App.Memberships.Plans;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Memberships.Plans.Dto
{
    public class GetPlansInput : PagedFilterInput
    {
        public bool? IsActive { get; set; }
    }

    public class BenefitDto : EntityDto<int>
    {
        public int PlanId { get; set; }
        public string PlanName { get; set; }
        public string Name { get; set; }
    }

    public class PlanDto : EntityDto<int>
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public int DurationMonths { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; }
        public List<BenefitDto> Benefits { get; set; } = new();
    }

    public class PlanBenefitInput
    {
        public int? Id { get; set; }

        [Required]
        [StringLength(Benefit.MaxNameLength, MinimumLength = 1)]
        public string Name { get; set; }
    }

    /// <summary>Los beneficios que no vienen en la lista se eliminan (borrado lógico).</summary>
    public class CreateOrEditPlanDto : EntityDto<int?>
    {
        [Required]
        [StringLength(Plan.MaxNameLength, MinimumLength = 1)]
        public string Name { get; set; }

        [StringLength(Plan.MaxDescriptionLength)]
        public string Description { get; set; }

        [Range(Plan.MinDurationMonths, Plan.MaxDurationMonths)]
        public int DurationMonths { get; set; }

        [Range(0.01, 99_999_999.99)]
        public decimal Price { get; set; }

        public bool IsActive { get; set; } = true;

        public List<PlanBenefitInput> Benefits { get; set; } = new();
    }

    public class GetBenefitsInput : PagedFilterInput
    {
        public int? PlanId { get; set; }
    }

    public class CreateOrEditBenefitDto : EntityDto<int?>
    {
        public int PlanId { get; set; }

        [Required]
        [StringLength(Benefit.MaxNameLength, MinimumLength = 1)]
        public string Name { get; set; }
    }
}
