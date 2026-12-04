using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.Linq.Extensions;
using Microsoft.EntityFrameworkCore;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Dto;

namespace StarterKit.Project.App.Shared
{
    /// <summary>
    /// CRUD común de los catálogos (estados, tipos, formas de pago). Cada catálogo define su permiso base
    /// (<c>Pages.X.Y</c>; las acciones son <c>.Create</c>, <c>.Edit</c>, <c>.Delete</c>), cómo crear y editar la entidad y cómo
    /// mapearla. <c>GetLookup</c> es para cualquier usuario autenticado (S-21). Los registros de sistema no se eliminan (S-50).
    /// </summary>
    [AbpAuthorize]
    public abstract class CatalogAppServiceBase<TEntity, TKey, TDto> : ProjectAppServiceBase
        where TEntity : CatalogEntity<TKey>
        where TDto : CatalogDto<TKey>
    {
        protected IRepository<TEntity, TKey> Repository { get; }

        protected CatalogAppServiceBase(IRepository<TEntity, TKey> repository)
        {
            Repository = repository;
        }

        protected abstract string PermissionName { get; }

        protected abstract TEntity CreateEntity(CreateOrEditCatalogDto<TKey> input);

        protected virtual void UpdateEntity(TEntity entity, CreateOrEditCatalogDto<TKey> input) => entity.Rename(input.Description);

        /// <summary>Filtro de activos para catálogos que lo tienen (formas de pago); null si no aplica.</summary>
        protected virtual Expression<Func<TEntity, bool>> GetActiveFilter() => null;

        public virtual async Task<PagedResultDto<TDto>> GetAll(GetCatalogInput input)
        {
            await PermissionChecker.AuthorizeAsync(PermissionName);

            var query = Repository.GetAll()
                .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => e.Description.ToLower().Contains(input.Filter.Trim().ToLower()));
            var activeFilter = GetActiveFilter();
            if (input.IsActive.HasValue && activeFilter != null)
            {
                query = input.IsActive.Value ? query.Where(activeFilter) : query.Where(Not(activeFilter));
            }

            var total = await query.CountAsync();
            var items = await query.OrderBy(SafeSorting(input.Sorting)).PageBy(input).ToListAsync();
            return new PagedResultDto<TDto>(total, ObjectMapper.Map<List<TDto>>(items));
        }

        public virtual async Task<TDto> GetForEdit(EntityDto<TKey> input)
        {
            await PermissionChecker.AuthorizeAsync(PermissionName);
            return ObjectMapper.Map<TDto>(await Repository.GetAsync(input.Id));
        }

        public virtual async Task<TDto> CreateOrEdit(CreateOrEditCatalogDto<TKey> input)
        {
            TEntity entity;
            if (input.IsNew)
            {
                await PermissionChecker.AuthorizeAsync(PermissionName + ".Create");
                entity = CreateEntity(input);
                await EnsureCodeIsFreeAsync(entity);
                await Repository.InsertAsync(entity);
            }
            else
            {
                await PermissionChecker.AuthorizeAsync(PermissionName + ".Edit");
                entity = await Repository.GetAsync(input.Id);
                UpdateEntity(entity, input);
            }

            await CurrentUnitOfWork.SaveChangesAsync();
            return ObjectMapper.Map<TDto>(entity);
        }

        public virtual async Task Delete(EntityDto<TKey> input)
        {
            await PermissionChecker.AuthorizeAsync(PermissionName + ".Delete");
            var entity = await Repository.GetAsync(input.Id);
            entity.EnsureDeletable();
            await Repository.DeleteAsync(entity);
        }

        public virtual async Task<ListResultDto<LookupDto<TKey>>> GetLookup()
        {
            var query = Repository.GetAll();
            var lookupFilter = GetActiveFilter();
            if (lookupFilter != null)
            {
                query = query.Where(lookupFilter);
            }

            var items = await query.OrderBy(e => e.Description).ToListAsync();
            return new ListResultDto<LookupDto<TKey>>(items.Select(e => new LookupDto<TKey>(e.Id, e.Description)).ToList());
        }

        /// <summary>Código único también entre eliminados (catálogos con PK de texto; los de PK entera no la traen).</summary>
        protected virtual async Task EnsureCodeIsFreeAsync(TEntity entity)
        {
            if (typeof(TKey) != typeof(string))
            {
                return;
            }

            using (CurrentUnitOfWork.DisableFilter(AbpDataFilters.SoftDelete))
            {
                if (await Repository.FirstOrDefaultAsync(entity.Id) != null)
                {
                    throw new BusinessRuleException("CatalogCodeAlreadyExists");
                }
            }
        }

        private static string SafeSorting(string sorting)
        {
            var field = (sorting ?? string.Empty).Trim().Split(' ')[0];
            var desc = sorting?.EndsWith(" desc", StringComparison.OrdinalIgnoreCase) == true ? " DESC" : string.Empty;
            return field.Equals("Description", StringComparison.OrdinalIgnoreCase) ? "Description" + desc : "Id" + desc;
        }

        private static Expression<Func<TEntity, bool>> Not(Expression<Func<TEntity, bool>> expression) =>
            Expression.Lambda<Func<TEntity, bool>>(Expression.Not(expression.Body), expression.Parameters);
    }
}
