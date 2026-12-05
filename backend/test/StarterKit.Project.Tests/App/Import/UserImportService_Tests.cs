using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using StarterKit.Project.App.Security.Users.Import;
using StarterKit.Project.App.Security.UserStatuses;
using StarterKit.Project.App.Shared.Domain;
using Xunit;

namespace StarterKit.Project.Tests.App.Import
{
    /// <summary>F5-05 (mínimo): filas buenas y malas → conteos; extensión inválida.</summary>
    public class UserImportService_Tests : ManagerTestBase
    {
        [Fact]
        public async Task Importa_las_filas_validas_y_reporta_las_malas_por_fila()
        {
            const string csv =
                "UserName;Name;Surname;EmailAddress;Identification;Role;Password\n" +
                "importado01;Ana;Ruiz;importado01@correo.com;0911111111;Asesor;Clave.Prueba2026!\n" +
                "importado02;Luis;Mora;importado02@correo.com;0911111112;supervisor;\n" +
                "mal;Eva;Paz;mal@correo.com;0911111113;Asesor;\n" +
                "importado03;Ivo;Sol;IMPORTADO01@correo.com;0911111114;Asesor;\n" +
                "importado04;Rosa;Luna;importado04@correo.com;0911111115;Admin;\n";
            var service = Resolve<IUserImportService>();

            var result = await service.ImportAsync("usuarios.csv", csv.Length, new MemoryStream(Encoding.UTF8.GetBytes(csv)));

            result.Total.ShouldBe(5);
            result.Succeeded.ShouldBe(2);
            result.Failed.ShouldBe(3);
            result.Errors.Select(e => (e.Row, e.Field)).ShouldBe(new[] { (4, "UserName"), (5, "EmailAddress"), (6, "Role") });

            await UsingDbContextAsync(async context =>
            {
                var generated = await context.Users.SingleAsync(u => u.UserName == "importado02");
                generated.StatusId.ShouldBe(UserStatusIds.Active);
                generated.PasswordResetCode.ShouldNotBeNull();
            });

            var ex = await Should.ThrowAsync<BusinessRuleException>(() =>
                service.ImportAsync("usuarios.txt", csv.Length, new MemoryStream(Encoding.UTF8.GetBytes(csv))));
            ex.Key.ShouldBe("ImportInvalidExtension");
        }
    }
}
