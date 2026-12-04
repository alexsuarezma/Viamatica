using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Memberships.Plans.Dto;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Memberships.Plans
{
    /// <summary>Beneficios (tabla <c>benefit</c>), sólo Admin. Cada cambio pasa por el agregado <see cref="Plan"/>.</summary>
    [AbpAuthorize(PermissionNames.Pages_Memberships_Benefits)]
    public class BenefitAppService : ProjectAppServiceBase, IBenefitAppService
    {
        private readonly IRepository<Benefit> _benefitRepository;
        private readonly IRepository<Plan> _planRepository;
        private readonly PlanManager _planManager;

        public BenefitAppService(IRepository<Benefit> benefitRepository, IRepository<Plan> planRepository, PlanManager planManager)
        {
            _benefitRepository = benefitRepository;
            _planRepository = planRepository;
            _planManager = planManager;
        }

        public async Task<PagedResultDto<BenefitDto>> GetAll(GetBenefitsInput input)
        {
            var query = from b in _benefitRepository.GetAll()
                            .WhereIf(input.PlanId.HasValue, b => b.PlanId == input.PlanId)
                            .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), b => b.Name.ToLower().Contains(input.Filter.Trim().ToLower()))
                        join p in _planRepository.GetAll() on b.PlanId equals p.Id
                        select new BenefitDto { Id = b.Id, PlanId = p.Id, PlanName = p.Name, Name = b.Name };
            var total = await query.CountAsync();
            var items = await query.OrderBy(b => b.PlanName).ThenBy(b => b.Name).PageBy(input).ToListAsync();
            return new PagedResultDto<BenefitDto>(total, items);
        }

        public async Task<CreateOrEditBenefitDto> GetForEdit(EntityDto<int> input)
        {
            var benefit = await _benefitRepository.GetAsync(input.Id);
            return new CreateOrEditBenefitDto { Id = benefit.Id, PlanId = benefit.PlanId, Name = benefit.Name };
        }

        public async Task<BenefitDto> CreateOrEdit(CreateOrEditBenefitDto input)
        {
            Plan plan;
            int benefitId;
            if (input.Id.HasValue)
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Memberships_Benefits_Edit);
                var benefit = await _benefitRepository.GetAsync(input.Id.Value);
                plan = await _planManager.GetWithBenefitsAsync(benefit.PlanId);
                plan.RenameBenefit(benefit.Id, input.Name);
                benefitId = benefit.Id;
                await CurrentUnitOfWork.SaveChangesAsync();
            }
            else
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Memberships_Benefits_Create);
                plan = await _planManager.GetWithBenefitsAsync(input.PlanId);
                var benefit = plan.AddBenefit(input.Name);
                await CurrentUnitOfWork.SaveChangesAsync();
                benefitId = benefit.Id;
            }

            return new BenefitDto { Id = benefitId, PlanId = plan.Id, PlanName = plan.Name, Name = input.Name.Trim() };
        }

        [AbpAuthorize(PermissionNames.Pages_Memberships_Benefits_Delete)]
        public async Task Delete(EntityDto<int> input)
        {
            var benefit = await _benefitRepository.GetAsync(input.Id);
            var plan = await _planManager.GetWithBenefitsAsync(benefit.PlanId);
            plan.RemoveBenefit(benefit.Id);
        }
    }
}
