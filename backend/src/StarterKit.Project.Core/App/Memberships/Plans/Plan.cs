using System;
using System.Collections.Generic;
using System.Linq;
using Abp.Domain.Entities.Auditing;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Memberships.Plans
{
    /// <summary>
    /// Plan (<c>plan</c>), raíz del agregado con sus beneficios. Nombre único entre no eliminados (lo valida <c>PlanManager</c>),
    /// duración de 1 a 36 meses y precio mayor que 0 con 2 decimales (S-49).
    /// </summary>
    public class Plan : FullAuditedEntity<int>
    {
        public const int MaxNameLength = 100;
        public const int MaxDescriptionLength = 150;
        public const int MinDurationMonths = 1;
        public const int MaxDurationMonths = 36;

        private readonly List<Benefit> _benefits = new();

        public string Name { get; private set; }

        public string Description { get; private set; }

        public int DurationMonths { get; private set; }

        public decimal Price { get; private set; }

        public bool IsActive { get; private set; }

        public IReadOnlyCollection<Benefit> Benefits => _benefits.AsReadOnly();

        protected Plan()
        {
        }

        public static Plan Create(string name, string description, int durationMonths, decimal price)
        {
            var plan = new Plan { IsActive = true };
            plan.Update(name, description, durationMonths, price);
            return plan;
        }

        /// <summary>Lanza <c>PlanDataInvalid</c> si la duración o el precio están fuera de rango.</summary>
        public void Update(string name, string description, int durationMonths, decimal price)
        {
            if (durationMonths < MinDurationMonths || durationMonths > MaxDurationMonths || !MoneyRules.IsValidAmount(price))
            {
                throw new BusinessRuleException("PlanDataInvalid");
            }

            var validName = DomainGuard.RequiredText(name, nameof(name), MaxNameLength);
            var validDescription = DomainGuard.OptionalText(description, nameof(description), MaxDescriptionLength);

            Name = validName;
            Description = validDescription;
            DurationMonths = durationMonths;
            Price = price;
        }

        public void Activate() => IsActive = true;

        public void Deactivate() => IsActive = false;

        /// <summary>Lanza <c>BenefitNameAlreadyExists</c> si el plan ya tiene un beneficio con ese nombre.</summary>
        public Benefit AddBenefit(string name)
        {
            var benefitName = DomainGuard.RequiredText(name, nameof(name), Benefit.MaxNameLength);
            EnsureUniqueBenefitName(benefitName, exceptBenefitId: null);
            var benefit = Benefit.Create(Id, benefitName);
            _benefits.Add(benefit);
            return benefit;
        }

        public void RenameBenefit(int benefitId, string name)
        {
            var benefit = GetBenefit(benefitId);
            var benefitName = DomainGuard.RequiredText(name, nameof(name), Benefit.MaxNameLength);
            EnsureUniqueBenefitName(benefitName, benefitId);
            benefit.Rename(benefitName);
        }

        public void RemoveBenefit(int benefitId)
        {
            _benefits.Remove(GetBenefit(benefitId));
        }

        private void EnsureUniqueBenefitName(string name, int? exceptBenefitId)
        {
            if (_benefits.Any(b => b.Id != exceptBenefitId && string.Equals(b.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new BusinessRuleException("BenefitNameAlreadyExists");
            }
        }

        private Benefit GetBenefit(int benefitId)
        {
            return _benefits.FirstOrDefault(b => b.Id == benefitId)
                   ?? throw new ArgumentException("El beneficio no pertenece al plan.", nameof(benefitId));
        }
    }
}
