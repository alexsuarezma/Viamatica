using System.Text.RegularExpressions;

namespace StarterKit.Project.Authorization.Users
{
    /// <summary>
    /// Reglas de nombre de usuario y contraseña definidas por la prueba.
    /// El frontend replica estos patrones en shared/helpers/user-validation.ts.
    /// </summary>
    public static class UserValidationRules
    {
        public const int UserNameMinLength = 10;
        public const int UserNameMaxLength = 24;

        /// <summary>
        /// 10 a 24 caracteres, inicia con una letra, al menos 2 números y el único carácter especial permitido es el punto.
        /// </summary>
        public const string UserNameRegex = @"^(?=(?:[^0-9]*[0-9]){2})[A-Za-z][A-Za-z0-9.]{9,23}$";

        public const int PasswordMinLength = 10;
        public const int PasswordMaxLength = 30;

        /// <summary>
        /// 10 a 30 caracteres sin espacios, con al menos una mayúscula, una minúscula, un número y un carácter especial.
        /// </summary>
        public const string PasswordRegex = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^A-Za-z0-9\s])\S{10,30}$";

        public static bool IsValidUserName(string userName)
        {
            return !string.IsNullOrEmpty(userName) && Regex.IsMatch(userName, UserNameRegex);
        }

        public static bool IsValidPassword(string password)
        {
            return !string.IsNullOrEmpty(password) && Regex.IsMatch(password, PasswordRegex);
        }
    }
}
