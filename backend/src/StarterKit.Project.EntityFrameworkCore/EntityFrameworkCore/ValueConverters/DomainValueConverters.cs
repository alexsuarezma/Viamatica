using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StarterKit.Project.App.Shared.ValueObjects;
using StarterKit.Project.EntityFrameworkCore.Encryption;

namespace StarterKit.Project.EntityFrameworkCore.ValueConverters
{
    /// <summary>Converters VO ↔ columna. Los VO validan al leer: un valor inválido en BD es un error de datos, no se oculta.</summary>
    public static class DomainValueConverters
    {
        public static readonly ValueConverter<MobilePhone, string> MobilePhone =
            new(v => v.Value, v => App.Shared.ValueObjects.MobilePhone.Create(v));

        public static readonly ValueConverter<Identification, string> Identification =
            new(v => v.Value, v => App.Shared.ValueObjects.Identification.Create(v));

        /// <summary>
        /// Identificación cifrada (ADR-002): VO → texto → AES determinístico. Una sola conversión por propiedad, así que la
        /// igualdad (<c>m.Identification == Identification.Create(x)</c>) cifra el parámetro y usa el índice único.
        /// </summary>
        public static ValueConverter<Identification, string> EncryptedIdentification() =>
            (ValueConverter<Identification, string>)Identification.ComposeWith(new EncryptedStringConverter());
    }
}
