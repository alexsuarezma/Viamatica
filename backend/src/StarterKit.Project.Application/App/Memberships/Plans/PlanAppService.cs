using System.Collections.Generic;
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
    /// <summary>Planes con beneficios (tablas <c>plan</c> y <c>benefit</c>): CRUD del Admin; lookup para autenticados.</summary>
    [AbpAuthorize]
    public class PlanAppService : ProjectAppServiceBase, IPlanAppService
    {
        private readonly IRepository<Plan> _planRepository;
        private readonly PlanManager _planManager;

        public PlanAppService(IRepository<Plan> planRepository, PlanManager planManager)
        {
            _planRepository = planRepository;
            _planManager = planManager;
        }

        [AbpAuthorize(PermissionNames.Pages_Memberships_Plans)]
        public async Task<PagedResultDto<PlanDto>> GetAll(GetPlansInput input)
        {
            var query = _planRepository.GetAllIncluding(p => p.Benefits)
                .WhereIf(input.IsActive.HasValue, p => p.IsActive == input.IsActive)
                .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), p => p.Name.ToLower().Contains(input.Filter.Trim().ToLower()));
            var total = await query.CountAsync();
            var plans = await query.OrderBy(p => p.DurationMonths).ThenBy(p => p.Name).PageBy(input).ToListAsync();
            return new PagedResultDto<PlanDto>(total, ObjectMapper.Map<List<PlanDto>>(plans));
        }

        [AbpAuthorize(PermissionNames.Pages_Memberships_Plans)]
        public async Task<CreateOrEditPlanDto> GetForEdit(EntityDto<int> input)
        {
            var plan = await _planManager.GetWithBenefitsAsync(input.Id);
            return new CreateOrEditPlanDto
            {
                Id = plan.Id,
                Name = plan.Name,
                Description = plan.Description,
                DurationMonths = plan.DurationMonths,
                Price = plan.Price,
                IsActive = plan.IsActive,
                Benefits = plan.Benefits.Select(b => new PlanBenefitInput { Id = b.Id, Name = b.Name }).ToList()
            };
        }

        public async Task<PlanDto> CreateOrEdit(CreateOrEditPlanDto input)
        {
            Plan plan;
            if (input.Id.HasValue)
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Memberships_Plans_Edit);
                plan = await _planManager.UpdateAsync(input.Id.Value, input.Name, input.Description, input.DurationMonths, input.Price);
            }
            else
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Memberships_Plans_Create);
                plan = await _planManager.CreateAsync(input.Name, input.Description, input.DurationMonths, input.Price);
            }

            if (input.IsActive)
            {
                plan.Activate();
            }
            else
            {
                plan.Deactivate();
            }

            SyncBenefits(plan, input.Benefits ?? new List<PlanBenefitInput>());
            await CurrentUnitOfWork.SaveChangesAsync();
            return ObjectMapper.Map<PlanDto>(await _planManager.GetWithBenefitsAsync(plan.Id));
        }

        [AbpAuthorize(PermissionNames.Pages_Memberships_Plans_Delete)]
        public async Task Delete(EntityDto<int> input)
        {
            await _planManager.DeleteAsync(input.Id);
        }

        /// <summary>Planes activos con sus beneficios (para inscribir y cambiar de plan, S-21).</summary>
        public async Task<ListResultDto<PlanDto>> GetLookup()
        {
            var plans = await _planRepository.GetAllIncluding(p => p.Benefits)
                .Where(p => p.IsActive).OrderBy(p => p.DurationMonths).ToListAsync();
            return new ListResultDto<PlanDto>(ObjectMapper.Map<List<PlanDto>>(plans));
        }

        /// <summary>Quita los que no vienen, renombra los que traen Id y agrega los nuevos, siempre por la raíz.</summary>
        private static void SyncBenefits(Plan plan, List<PlanBenefitInput> benefits)
        {
            var keep = benefits.Where(b => b.Id.HasValue).Select(b => b.Id.Value).ToHashSet();
            foreach (var removed in plan.Benefits.Where(b => !keep.Contains(b.Id)).Select(b => b.Id).ToList())
            {
                plan.RemoveBenefit(removed);
            }

            foreach (var benefit in benefits.Where(b => b.Id.HasValue))
            {
                plan.RenameBenefit(benefit.Id.Value, benefit.Name);
            }

            foreach (var benefit in benefits.Where(b => !b.Id.HasValue))
            {
                plan.AddBenefit(benefit.Name);
            }
        }
    }
}
