using System;
using System.ComponentModel.DataAnnotations;
using Abp.Application.Services.Dto;
using Abp.Runtime.Validation;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Shared.Dto
{
    /// <summary>Entrada paginada con filtro de texto libre.</summary>
    public class PagedFilterInput : PagedAndSortedResultRequestDto
    {
        /// <summary>Puede ser un correo o una identificación completos (búsqueda por igualdad): nunca se audita.</summary>
        [StringLength(100)]
        [Abp.Auditing.DisableAuditing]
        public string Filter { get; set; }
    }

    public class GetCatalogInput : PagedFilterInput
    {
        public bool? IsActive { get; set; }
    }

    public class CatalogDto<TKey> : EntityDto<TKey>
    {
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public bool IsSystem { get; set; }
    }

    /// <summary>
    /// Alta o edición de un catálogo. Con PK de texto, <see cref="Id"/> es el código y <see cref="IsNew"/> distingue el alta;
    /// con PK entera, <see cref="IsNew"/> = true ignora <see cref="Id"/> (lo genera la BD).
    /// </summary>
    public class CreateOrEditCatalogDto<TKey>
    {
        public TKey Id { get; set; }

        public bool IsNew { get; set; }

        [Required]
        [StringLength(100)]
        public string Description { get; set; }

        public bool IsActive { get; set; } = true;

        /// <summary>Sólo <c>AttentionStatus</c> (Id entero + código de 3 letras); los demás catálogos lo ignoran.</summary>
        [StringLength(3)]
        public string Code { get; set; }
    }

    public class LookupDto<TKey>
    {
        public LookupDto()
        {
        }

        public LookupDto(TKey id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        public TKey Id { get; set; }
        public string DisplayName { get; set; }
    }

    /// <summary>Rango de fechas de negocio inclusivo (S-53): por defecto hoy, máximo 366 días.</summary>
    public class DateRangeInput : ICustomValidate
    {
        public const int MaxDays = 366;

        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }

        public void AddValidationErrors(CustomValidationContext context)
        {
            if (From.HasValue && To.HasValue && (From > To || To.Value.DayNumber - From.Value.DayNumber > MaxDays))
            {
                throw new BusinessRuleException("DateRangeInvalid");
            }
        }

        public (DateOnly From, DateOnly To) Resolve(DateOnly today) => (From ?? To ?? today, To ?? From ?? today);
    }
}
