using AutoMapper;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Memberships.PaymentMethods.MapProfile
{
    public class PaymentMethodMapProfile : Profile
    {
        public PaymentMethodMapProfile()
        {
            CreateMap<PaymentMethod, CatalogDto<int>>();
        }
    }
}