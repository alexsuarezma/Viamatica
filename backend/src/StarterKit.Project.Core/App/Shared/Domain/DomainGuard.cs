using System;
using System.Text.RegularExpressions;

namespace StarterKit.Project.App.Shared.Domain
{
    /// <summary>
    /// Guardas de programación para las entidades. Los DTO validan antes la entrada del usuario;
    /// si algo llega aquí mal formado es un error del llamador (<see cref="ArgumentException"/>), no una regla de negocio.
    /// </summary>
    public static class DomainGuard
    {
        /// <summary>Texto obligatorio: lo recorta y valida su longitud.</summary>
        public static string RequiredText(string value, string name, int maxLength, int minLength = 1)
        {
            var trimmed = value?.Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.Length < minLength || trimmed.Length > maxLength)
            {
                throw new ArgumentException($"{name} debe tener entre {minLength} y {maxLength} caracteres.", name);
            }

            return trimmed;
        }

        /// <summary>Texto opcional: devuelve null si viene vacío; si no, lo recorta y valida su longitud.</summary>
        public static string OptionalText(string value, string name, int maxLength)
        {
            var trimmed = value?.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                return null;
            }

            if (trimmed.Length > maxLength)
            {
                throw new ArgumentException($"{name} admite como máximo {maxLength} caracteres.", name);
            }

            return trimmed;
        }

        public static long PositiveId(long value, string name)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(name);
            }

            return value;
        }

        /// <summary>Código de catálogo de 3 letras mayúsculas (ACT, INS, VEN…).</summary>
        public static string CatalogCode(string value, string name)
        {
            var code = value?.Trim().ToUpperInvariant();
            if (code == null || !Regex.IsMatch(code, CatalogConsts.CodeRegex))
            {
                throw new ArgumentException($"{name} debe tener 3 letras mayúsculas.", name);
            }

            return code;
        }
    }
}
