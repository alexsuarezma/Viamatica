using System.Linq;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Authorization.Users;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using StarterKit.Project.App.Shared.Security;
using StarterKit.Project.Authorization;
using StarterKit.Project.Authorization.Users;
using StarterKit.Project.EntityFrameworkCore;
using Xunit;

namespace StarterKit.Project.Tests.Security
{
    /// <summary>
    /// El correo se guarda cifrado (enc:v1:) pero ABP lo sigue encontrando por igualdad sobre el valor normalizado
    /// y el login por correo funciona (ADR-002).
    /// </summary>
    public class EncryptedEmail_Tests : ProjectTestBase
    {
        private const string Email = "Ana.Perez@Example.com";
        private const string Password = "Clave.Segura9";

        [Fact]
        public async Task Email_se_guarda_cifrado_y_FindByEmail_y_login_por_correo_funcionan()
        {
            await WithUnitOfWorkAsync(() => Resolve<UserRegistrationManager>()
                .RegisterAsync("Ana", "Perez", Email, "ana.perez12", Password, true));

            await WithUnitOfWorkAsync(async () =>
            {
                var found = await Resolve<UserManager>().FindByEmailAsync(Email);
                found.ShouldNotBeNull();
                found.EmailAddress.ShouldBe(Email); // el dominio ve el valor en claro
            });

            var byEmail = await Resolve<LogInManager>().LoginAsync(Email, Password, "Default");
            byEmail.Result.ShouldBe(AbpLoginResultType.Success);

            var byEmailUpper = await Resolve<LogInManager>().LoginAsync(Email.ToUpperInvariant(), Password, "Default");
            byEmailUpper.Result.ShouldBe(AbpLoginResultType.Success);

            var byName = await Resolve<LogInManager>().LoginAsync("ana.perez12", Password, "Default");
            byName.Result.ShouldBe(AbpLoginResultType.Success);

            var (rawEmail, rawNormalized) = ReadPersistedEmail("ana.perez12");
            rawEmail.ShouldStartWith(FieldEncryptionConsts.Prefix);
            rawNormalized.ShouldStartWith(FieldEncryptionConsts.Prefix);
            rawEmail.ShouldNotContain("Example");
        }

        [Fact]
        public async Task Correo_con_prefijo_falso_se_cifra_y_se_lee_sin_error()
        {
            await WithUnitOfWorkAsync(() => Resolve<UserRegistrationManager>()
                .RegisterAsync("Eve", "Hacker", "enc:v1:a@b.co", "eve.hacker12", Password, true));

            await WithUnitOfWorkAsync(async () =>
            {
                var found = await Resolve<UserManager>().FindByEmailAsync("enc:v1:a@b.co");
                found.ShouldNotBeNull();
                found.EmailAddress.ShouldBe("enc:v1:a@b.co");
            });

            var (rawEmail, _) = ReadPersistedEmail("eve.hacker12");
            rawEmail.ShouldNotBe("enc:v1:a@b.co");
            rawEmail.ShouldStartWith(FieldEncryptionConsts.Prefix);
        }

        /// <summary>
        /// Valor que EF entrega al proveedor al persistir (salida del converter configurado en el modelo). El almacén
        /// InMemory guarda los valores del modelo sin aplicar converters, así que no permite leer el valor "en reposo";
        /// la lectura real de la BD se verifica en las pruebas con PostgreSQL (Testcontainers) y con psql.
        /// </summary>
        private (string Email, string Normalized) ReadPersistedEmail(string userName)
        {
            return UsingDbContext(context =>
            {
                var user = context.Users.IgnoreQueryFilters().Single(u => u.UserName == userName);
                var entityType = context.Model.FindEntityType(typeof(User));

                string ToProvider(string property, string value) =>
                    (string)entityType.FindProperty(property).GetValueConverter().ConvertToProvider(value);

                return (ToProvider(nameof(User.EmailAddress), user.EmailAddress),
                        ToProvider(nameof(User.NormalizedEmailAddress), user.NormalizedEmailAddress));
            });
        }
    }
}
