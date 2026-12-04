using System;
using System.Security.Cryptography;
using System.Text;
using StarterKit.Project.App.Shared.Security;

namespace StarterKit.Project.EntityFrameworkCore.Encryption
{
    /// <summary>
    /// AES-256-CBC determinístico y autenticado (esquema tipo SIV): IV = primeros 16 bytes de
    /// HMAC-SHA256(claveMac, textoPlano). Salida: <c>enc:v1:</c> + Base64(IV || cifrado). Al descifrar se
    /// recalcula el HMAC del texto plano y se compara con el IV: una clave equivocada o un valor alterado
    /// producen <see cref="CryptographicException"/> (sin incluir el valor). Las claves AES y MAC se derivan
    /// con HKDF de la clave maestra (Encryption:Key, 32 bytes). Ver ADR-002.
    /// </summary>
    public class DeterministicAesFieldEncryptor : IFieldEncryptor
    {
        private const int KeyLength = 32;
        private const int IvLength = 16;

        private readonly byte[] _aesKey;
        private readonly byte[] _macKey;

        /// <param name="base64Key">Clave maestra de 32 bytes en Base64. Nunca se incluye en mensajes de error.</param>
        public DeterministicAesFieldEncryptor(string base64Key)
        {
            var master = ParseKey(base64Key);
            _aesKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, master, KeyLength, null, Encoding.UTF8.GetBytes("viamatica/field-encryption/aes/v1"));
            _macKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, master, KeyLength, null, Encoding.UTF8.GetBytes("viamatica/field-encryption/mac/v1"));
            KeyFingerprint = Convert.ToBase64String(HMACSHA256.HashData(_macKey, Encoding.UTF8.GetBytes("fingerprint")), 0, 8);
        }

        /// <summary>Huella corta (no reversible) de la clave, para detectar reconfiguraciones con otra clave.</summary>
        public string KeyFingerprint { get; }

        public bool IsEncrypted(string value) =>
            value != null && value.StartsWith(FieldEncryptionConsts.Prefix, StringComparison.Ordinal);

        /// <summary>Cifra SIEMPRE, aunque el texto ya empiece con el prefijo (puede ser una entrada del usuario).</summary>
        public string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText))
            {
                return plainText;
            }

            var plain = Encoding.UTF8.GetBytes(plainText);
            var iv = HMACSHA256.HashData(_macKey, plain).AsSpan(0, IvLength).ToArray();

            using var aes = Aes.Create();
            aes.Key = _aesKey;
            var cipher = aes.EncryptCbc(plain, iv, PaddingMode.PKCS7);

            var payload = new byte[IvLength + cipher.Length];
            Buffer.BlockCopy(iv, 0, payload, 0, IvLength);
            Buffer.BlockCopy(cipher, 0, payload, IvLength, cipher.Length);
            return FieldEncryptionConsts.Prefix + Convert.ToBase64String(payload);
        }

        /// <summary>
        /// Idempotente para migración de datos: si el valor lleva el prefijo Y descifra y verifica con la clave
        /// actual lo devuelve igual; en cualquier otro caso (incluido un prefijo falso) lo cifra.
        /// Precondición: la clave ya fue verificada con el testigo de clave; con una clave equivocada trataría datos
        /// cifrados con la clave correcta como texto en claro y los re-cifraría.
        /// </summary>
        public string EncryptIfPlain(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            if (IsEncrypted(value) && TryDecrypt(value, out _))
            {
                return value;
            }

            return Encrypt(value);
        }

        /// <summary>Descifra y verifica. Valores sin prefijo (datos legados en claro) se devuelven sin cambios.</summary>
        /// <exception cref="CryptographicException">Valor alterado, malformado o cifrado con otra clave.</exception>
        public string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText) || !IsEncrypted(cipherText))
            {
                return cipherText;
            }

            byte[] payload;
            try
            {
                payload = Convert.FromBase64String(cipherText.Substring(FieldEncryptionConsts.Prefix.Length));
            }
            catch (FormatException)
            {
                throw new CryptographicException("Valor cifrado con formato inválido.");
            }

            if (payload.Length <= IvLength || (payload.Length - IvLength) % 16 != 0)
            {
                throw new CryptographicException("Valor cifrado con formato inválido.");
            }

            var iv = payload.AsSpan(0, IvLength);
            var cipher = payload.AsSpan(IvLength);

            byte[] plain;
            using (var aes = Aes.Create())
            {
                aes.Key = _aesKey;
                plain = aes.DecryptCbc(cipher, iv, PaddingMode.PKCS7);
            }

            var expectedIv = HMACSHA256.HashData(_macKey, plain).AsSpan(0, IvLength);
            if (!CryptographicOperations.FixedTimeEquals(expectedIv, iv))
            {
                throw new CryptographicException("El valor cifrado no se pudo verificar (clave incorrecta o dato alterado).");
            }

            return Encoding.UTF8.GetString(plain);
        }

        /// <summary>Intenta descifrar y verificar un valor con prefijo.</summary>
        public bool TryDecrypt(string value, out string plain)
        {
            try
            {
                plain = Decrypt(value);
                return true;
            }
            catch (CryptographicException)
            {
                plain = null;
                return false;
            }
        }

        private static byte[] ParseKey(string base64Key)
        {
            const string hint = " Defínela con la variable de entorno Encryption__Key (32 bytes en Base64).";

            if (string.IsNullOrWhiteSpace(base64Key) || base64Key.StartsWith("<", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Falta la configuración 'Encryption:Key'." + hint);
            }

            byte[] key;
            try
            {
                key = Convert.FromBase64String(base64Key.Trim());
            }
            catch (FormatException)
            {
                throw new InvalidOperationException("'Encryption:Key' no es Base64 válido." + hint);
            }

            if (key.Length != KeyLength)
            {
                throw new InvalidOperationException(
                    $"'Encryption:Key' debe tener {KeyLength} bytes (tiene {key.Length})." + hint);
            }

            return key;
        }
    }
}
