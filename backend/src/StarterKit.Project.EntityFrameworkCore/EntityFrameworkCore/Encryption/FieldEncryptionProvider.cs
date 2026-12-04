using System;
using StarterKit.Project.App.Shared.Security;

namespace StarterKit.Project.EntityFrameworkCore.Encryption
{
    /// <summary>
    /// Punto de acceso estático al cifrador para los ValueConverter de EF (el modelo se construye una
    /// sola vez por proceso y no tiene acceso al contenedor). Lo configura <c>ProjectEntityFrameworkModule</c>
    /// al iniciar; el acceso es perezoso para que <c>dotnet ef</c> pueda construir el modelo sin clave.
    /// </summary>
    public static class FieldEncryptionProvider
    {
        private static IFieldEncryptor _current;
        private static string _fingerprint;

        public static IFieldEncryptor Current =>
            _current ?? throw new InvalidOperationException(
                "El cifrado de campos no está configurado (Encryption:Key). Defínela con la variable de entorno Encryption__Key.");

        /// <summary>Configura el cifrador. Reconfigurar con la MISMA clave es inocuo; con otra clave lanza excepción.</summary>
        public static void Configure(DeterministicAesFieldEncryptor encryptor)
        {
            lock (typeof(FieldEncryptionProvider))
            {
                if (_current != null && _fingerprint != encryptor.KeyFingerprint)
                {
                    throw new InvalidOperationException(
                        "El cifrado de campos ya está configurado con otra clave (Encryption:Key); no se puede reconfigurar en el mismo proceso.");
                }

                _current = encryptor;
                _fingerprint = encryptor.KeyFingerprint;
            }
        }
    }

    /// <summary>Adaptador que delega en <see cref="FieldEncryptionProvider.Current"/> en cada llamada.</summary>
    public sealed class ProviderFieldEncryptor : IFieldEncryptor
    {
        public string Encrypt(string plainText) => FieldEncryptionProvider.Current.Encrypt(plainText);
        public string EncryptIfPlain(string value) => FieldEncryptionProvider.Current.EncryptIfPlain(value);
        public string Decrypt(string cipherText) => FieldEncryptionProvider.Current.Decrypt(cipherText);
        public bool IsEncrypted(string value) => FieldEncryptionProvider.Current.IsEncrypted(value);
    }
}
