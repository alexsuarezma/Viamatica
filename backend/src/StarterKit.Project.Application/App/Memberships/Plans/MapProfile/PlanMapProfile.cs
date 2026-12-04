using AutoMapper;
using StarterKit.Project.App.Memberships.Plans.Dto;

namespace StarterKit.Project.App.Memberships.Plans.MapProfile
{
    public class PlanMapProfile : Profile
    {
        public PlanMapProfile()
        {
            CreateMap<Benefit, BenefitDto>().ForMember(d => d.PlanName, o => o.Ignore());
            CreateMap<Plan, PlanDto>();
        }
    }
}
