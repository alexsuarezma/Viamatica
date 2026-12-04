namespace StarterKit.Project.App.Shared.Security
{
    /// <summary>
    /// Puerto de cifrado de campos sensibles (correo, identificación). El cifrado es determinístico
    /// (mismo texto plano = mismo cifrado) para permitir igualdad, índices únicos y login por correo.
    /// Ver ADR-002.
    /// </summary>
    public interface IFieldEncryptor
    {
        /// <summary>Cifra SIEMPRE el valor (aunque empiece con <c>enc:v1:</c>: puede ser una entrada del usuario). Null/vacío se devuelven sin cambios.</summary>
        string Encrypt(string plainText);

        /// <summary>
        /// Para migración de datos legados: devuelve el valor igual sólo si lleva el prefijo y además descifra y
        /// verifica con la clave actual; en otro caso lo cifra.
        /// Precondición: la clave ya fue verificada con el testigo de clave (<c>SensitiveDataEncryptionMigrator</c>);
        /// con una clave equivocada trataría los datos cifrados con la clave correcta como texto en claro y los re-cifraría.
        /// </summary>
        string EncryptIfPlain(string value);

        /// <summary>Descifra y verifica el valor. Si no lleva el prefijo (dato legado en claro) lo devuelve igual. Lanza CryptographicException si no verifica.</summary>
        string Decrypt(string cipherText);

        /// <summary>Indica si el valor ya está cifrado (lleva el prefijo de versión).</summary>
        bool IsEncrypted(string value);
    }

    public static class FieldEncryptionConsts
    {
        /// <summary>Prefijo de versión del formato cifrado.</summary>
        public const string Prefix = "enc:v1:";

        /// <summary>Longitud de columna para campos cifrados.</summary>
        /// <remarks>
        /// 1100 cubre el peor caso de 256 caracteres no ASCII (3 bytes UTF-8 por carácter: 768 bytes, con IV y relleno
        /// 800 bytes, 1068 caracteres Base64 + prefijo = 1075). Los DTO limitan la entrada a 256 caracteres.
        /// </remarks>
        public const int ColumnLength = 1100;

        /// <summary>Clave de configuración (variable de entorno Encryption__Key): 32 bytes en Base64.</summary>
        public const string ConfigurationKey = "Encryption:Key";
    }
}
