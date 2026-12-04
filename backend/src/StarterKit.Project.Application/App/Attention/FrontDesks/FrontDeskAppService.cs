using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Linq.Extensions;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Attention.DeskSessions;
using StarterKit.Project.App.Attention.FrontDesks.Dto;
using StarterKit.Project.App.Shared.Dto;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.App.Attention.FrontDesks
{
    /// <summary>Puntos de atención (tabla <c>frontdesk</c>): CRUD del Admin; lookup para autenticados.</summary>
    [AbpAuthorize]
    public class FrontDeskAppService : ProjectAppServiceBase, IFrontDeskAppService
    {
        private readonly IRepository<FrontDesk> _deskRepository;
        private readonly IRepository<UserDesk> _userDeskRepository;
        private readonly IRepository<DeskSession> _sessionRepository;
        private readonly FrontDeskManager _manager;

        public FrontDeskAppService(
            IRepository<FrontDesk> deskRepository,
            IRepository<UserDesk> userDeskRepository,
            IRepository<DeskSession> sessionRepository,
            FrontDeskManager manager)
        {
            _deskRepository = deskRepository;
            _userDeskRepository = userDeskRepository;
            _sessionRepository = sessionRepository;
            _manager = manager;
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_FrontDesks)]
        public async Task<PagedResultDto<FrontDeskDto>> GetAll(GetFrontDesksInput input)
        {
            var query = _deskRepository.GetAll()
                .WhereIf(input.IsActive.HasValue, d => d.IsActive == input.IsActive)
                .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), d => d.Name.ToLower().Contains(input.Filter.Trim().ToLower()));
            var total = await query.CountAsync();
            var items = await Project(query.OrderBy(d => d.Name).PageBy(input)).ToListAsync();
            return new PagedResultDto<FrontDeskDto>(total, items);
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_FrontDesks)]
        public async Task<CreateOrEditFrontDeskDto> GetForEdit(EntityDto<int> input)
        {
            var desk = await _deskRepository.GetAsync(input.Id);
            return new CreateOrEditFrontDeskDto { Id = desk.Id, Name = desk.Name, IsActive = desk.IsActive };
        }

        public async Task<FrontDeskDto> CreateOrEdit(CreateOrEditFrontDeskDto input)
        {
            FrontDesk desk;
            if (input.Id.HasValue)
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Attention_FrontDesks_Edit);
                desk = await _manager.GetWithAdvisorsAsync(input.Id.Value);
                await _manager.RenameAsync(desk, input.Name);
            }
            else
            {
                await PermissionChecker.AuthorizeAsync(PermissionNames.Pages_Attention_FrontDesks_Create);
                desk = await _manager.CreateAsync(input.Name);
            }

            await ApplyStatusAsync(desk, input.IsActive);
            await CurrentUnitOfWork.SaveChangesAsync();
            return await GetDtoAsync(desk.Id);
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_FrontDesks_Delete)]
        public async Task Delete(EntityDto<int> input)
        {
            await _manager.DeleteAsync(input.Id);
        }

        [AbpAuthorize(PermissionNames.Pages_Attention_FrontDesks_ChangeStatus)]
        public async Task<FrontDeskDto> ChangeStatus(ChangeFrontDeskStatusInput input)
        {
            var desk = await _manager.GetWithAdvisorsAsync(input.Id);
            await ApplyStatusAsync(desk, input.IsActive);
            await CurrentUnitOfWork.SaveChangesAsync();
            return await GetDtoAsync(desk.Id);
        }

        public async Task<ListResultDto<LookupDto<int>>> GetLookup(GetFrontDeskLookupInput input)
        {
            var desks = await _deskRepository.GetAll()
                .WhereIf(input?.OnlyActive != false, d => d.IsActive)
                .OrderBy(d => d.Name)
                .Select(d => new LookupDto<int>(d.Id, d.Name))
                .ToListAsync();
            return new ListResultDto<LookupDto<int>>(desks);
        }

        private async Task ApplyStatusAsync(FrontDesk desk, bool isActive)
        {
            if (isActive)
            {
                desk.Activate();
            }
            else if (desk.IsActive)
            {
                await _manager.DeactivateAsync(desk);
            }
        }

        private Task<FrontDeskDto> GetDtoAsync(int deskId) =>
            Project(_deskRepository.GetAll().Where(d => d.Id == deskId)).SingleAsync();

        private IQueryable<FrontDeskDto> Project(IQueryable<FrontDesk> desks) =>
            desks.Select(d => new FrontDeskDto
            {
                Id = d.Id,
                Name = d.Name,
                IsActive = d.IsActive,
                AssignedAdvisorsCount = _userDeskRepository.GetAll().Count(ud => ud.DeskId == d.Id),
                HasOpenSession = _sessionRepository.GetAll().Any(s => s.DeskId == d.Id && s.EndTime == null)
            });
    }
}
