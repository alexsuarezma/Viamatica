using System;
using System.Linq.Expressions;
using Abp.Domain.Repositories;
using StarterKit.Project.App.Shared;
using StarterKit.Project.App.Shared.Dto;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Memberships.PaymentMethods
{
    /// <summary>Catálogo <c>PaymentMethod</c>: CRUD del Admin y lookup para autenticados.</summary>
    public class PaymentMethodAppService : CatalogAppServiceBase<PaymentMethod, int, CatalogDto<int>>, IPaymentMethodAppService
    {
        public PaymentMethodAppService(IRepository<PaymentMethod, int> repository)
            : base(repository)
        {
        }

        protected override string PermissionName => PermissionNames.Pages_Memberships_PaymentMethods;

        protected override Expression<Func<PaymentMethod, bool>> GetActiveFilter() => e => e.IsActive;

        protected override PaymentMethod CreateEntity(CreateOrEditCatalogDto<int> input) => Apply(PaymentMethod.Create(input.Description), input);

        protected override void UpdateEntity(PaymentMethod entity, CreateOrEditCatalogDto<int> input)
        {
            base.UpdateEntity(entity, input);
            Apply(entity, input);
        }

        private static PaymentMethod Apply(PaymentMethod entity, CreateOrEditCatalogDto<int> input)
        {
            if (input.IsActive)
            {
                entity.Activate();
            }
            else
            {
                entity.Deactivate();
            }

            return entity;
        }    }
}