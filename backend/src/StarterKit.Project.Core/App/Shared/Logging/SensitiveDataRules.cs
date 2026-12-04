using System;
using System.Linq;
using System.Reflection;
using Abp.Auditing;

namespace StarterKit.Project.App.Shared.Logging
{
    /// <summary>
    /// Regla única para decidir si un dato es sensible y no debe escribirse en logs.
    /// La comparten la política de destructuring de Serilog y el interceptor de auditoría de EF.
    /// </summary>
    public static class SensitiveDataRules
    {
        public const string Mask = "***";

        private static readonly string[] SensitiveNameFragments =
        {
            "Password", "SecurityStamp", "Email", "Identification", "Token", "ResetCode",
            "PhoneNumber", "MobilePhone", "Secret", "ConnectionString", "ProviderKey", "ClaimValue", "Jti"
        };

        public static bool IsSensitiveName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            return SensitiveNameFragments.Any(f => name.Contains(f, StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsSensitive(MemberInfo member)
        {
            if (member == null)
            {
                return false;
            }

            return IsSensitiveName(member.Name)
                   || member.IsDefined(typeof(SensitiveDataAttribute), true)
                   || member.IsDefined(typeof(DisableAuditingAttribute), true);
        }
    }
}
