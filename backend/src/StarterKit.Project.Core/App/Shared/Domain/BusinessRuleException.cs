using System;
using System.Globalization;
using Abp.Localization;
using Abp.UI;

namespace StarterKit.Project.App.Shared.Domain
{
    /// <summary>
    /// Regla de negocio violada. Lleva la clave de localización (<see cref="Key"/>) y resuelve el mensaje
    /// en es-EC al leer <see cref="Message"/>, de modo que las entidades no dependen de un <c>L()</c> inyectado.
    /// Los tests comparan <see cref="Key"/>, no el texto.
    /// </summary>
    public class BusinessRuleException : UserFriendlyException
    {
        public string Key { get; }

        public object[] Arguments { get; }

        public BusinessRuleException(string key, params object[] arguments)
            : base(key)
        {
            Key = key;
            Arguments = arguments ?? Array.Empty<object>();
        }

        public override string Message => Localize();

        private string Localize()
        {
            string text;
            try
            {
                text = LocalizationHelper.GetString(ProjectConsts.LocalizationSourceName, Key);
            }
            catch (Exception)
            {
                // Fuera del contenedor de ABP (p. ej. pruebas unitarias puras) se devuelve la clave.
                text = Key;
            }

            return Arguments.Length == 0 ? text : string.Format(CultureInfo.CurrentCulture, text, Arguments);
        }
    }
}
