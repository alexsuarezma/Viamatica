using Shouldly;
using StarterKit.Project.Authorization.Users;
using Xunit;

namespace StarterKit.Project.Tests.Authorization
{
    public class UserValidationRules_Tests
    {
        [Theory]
        [InlineData("jperez.ab12")]
        [InlineData("asesor0001")]
        [InlineData("Administrador01")]
        [InlineData("a1b2cdefghij")]
        [InlineData("abcdefgh12")] // 10 exactos
        [InlineData("abcdefghi12345678901234")] // 23
        [InlineData("abcdefghij1234567890123.")] // 24
        public void UserName_valido(string userName)
        {
            UserValidationRules.IsValidUserName(userName).ShouldBeTrue();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("abc12")] // corto
        [InlineData("abcdefghij1234567890123456")] // largo (26)
        [InlineData("1abcdefgh12")] // empieza con dígito
        [InlineData("abcdefghij1")] // un solo dígito
        [InlineData("abcdefghijk")] // sin dígitos
        [InlineData("abcdef_gh12")] // guion bajo
        [InlineData("abcdef-gh12")] // guion
        [InlineData("abcdef@gh12")] // arroba
        [InlineData("abcdef gh12")] // espacio
        [InlineData(".abcdefgh12")] // empieza con punto
        public void UserName_invalido(string userName)
        {
            UserValidationRules.IsValidUserName(userName).ShouldBeFalse();
        }

        [Theory]
        [InlineData("Abcdef123!")]
        [InlineData("Clave.Segura9")]
        [InlineData("Abcdefgh1#Abcdefgh1#Abcdefgh1#")] // 30
        public void Password_valida(string password)
        {
            UserValidationRules.IsValidPassword(password).ShouldBeTrue();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Abcdef12!")] // 9
        [InlineData("Abcdefgh1#Abcdefgh1#Abcdefgh1#x")] // 31
        [InlineData("abcdefg123!")] // sin mayúscula
        [InlineData("ABCDEFG123!")] // sin minúscula
        [InlineData("Abcdefghij!")] // sin número
        [InlineData("Abcdefg1234")] // sin especial
        [InlineData("Abcdef 123!")] // espacio
        [InlineData(" Abcdef123!")] // espacio al inicio
        public void Password_invalida(string password)
        {
            UserValidationRules.IsValidPassword(password).ShouldBeFalse();
        }
    }
}
