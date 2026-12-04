using System;
using StarterKit.Project.App.Shared.Domain;

namespace StarterKit.Project.App.Memberships.PaymentMethods
{
    /// <summary>Catálogo <c>methodpayment</c>. Una forma inactiva no se ofrece para inscribir, pagar ni cambiar.</summary>
    public class PaymentMethod : CatalogEntity<int>
    {
        public const int MaxDescriptionLengthValue = 50;

        protected override int MaxDescriptionLength => MaxDescriptionLengthValue;

        public bool IsActive { get; private set; }

        protected PaymentMethod()
        {
        }

        public static PaymentMethod Create(string description)
        {
            return Build(0, description, isSystem: false);
        }

        /// <summary>Registro de sistema con Id fijo (semilla).</summary>
        public static PaymentMethod CreateSystem(int id, string description)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id));
            }

            return Build(id, description, isSystem: true);
        }

        public void Activate() => IsActive = true;

        public void Deactivate() => IsActive = false;

        /// <summary>Lanza <c>PaymentMethodInactive</c>.</summary>
        public void EnsureActive()
        {
            if (!IsActive)
            {
                throw new BusinessRuleException("PaymentMethodInactive");
            }
        }

        private static PaymentMethod Build(int id, string description, bool isSystem)
        {
            var method = new PaymentMethod { Id = id, IsActive = true };
            method.Initialize(description, isSystem);
            return method;
        }
    }

    public static class PaymentMethodIds
    {
        public const int Cash = 1;
        public const int CreditCard = 2;
        public const int DebitCard = 3;
        public const int Transfer = 4;
        public const int AutomaticDebit = 5;
    }
}
