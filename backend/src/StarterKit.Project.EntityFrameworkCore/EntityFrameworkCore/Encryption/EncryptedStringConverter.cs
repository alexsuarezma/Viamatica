using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StarterKit.Project.App.Shared.Security;

namespace StarterKit.Project.EntityFrameworkCore.Encryption
{
    /// <summary>
    /// Cifra SIEMPRE al escribir (aunque el valor empiece con <c>enc:v1:</c>: es entrada del usuario) y descifra al
    /// leer. Null-safe. Las comparaciones por igualdad (<c>== valor</c>) cifran el parámetro con este mismo converter.
    /// </summary>
    public class EncryptedStringConverter : ValueConverter<string, string>
    {
        public EncryptedStringConverter()
            : this(new ProviderFieldEncryptor())
        {
        }

        public EncryptedStringConverter(IFieldEncryptor encryptor)
            : base(
                v => v == null ? null : encryptor.Encrypt(v),
                v => v == null ? null : encryptor.Decrypt(v))
        {
        }
    }

    public static class EncryptedPropertyExtensions
    {
        /// <summary>Marca la propiedad como cifrada (AES determinístico) y fija la columna en varchar(1100).</summary>
        public static PropertyBuilder<string> IsEncrypted(this PropertyBuilder<string> property)
        {
            return property
                .HasConversion(new EncryptedStringConverter())
                .HasMaxLength(FieldEncryptionConsts.ColumnLength);
        }
    }
}
