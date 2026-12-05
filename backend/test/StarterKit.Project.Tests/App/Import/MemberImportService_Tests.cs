using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Shouldly;
using StarterKit.Project.App.Members.Members.Import;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.Authorization.Roles;
using Xunit;

namespace StarterKit.Project.Tests.App.Import
{
    /// <summary>F5-05 (mínimo): filas buenas y malas → conteos; extensión inválida.</summary>
    public class MemberImportService_Tests : ManagerTestBase
    {
        [Fact]
        public async Task Importa_las_filas_validas_y_reporta_las_malas_por_fila()
        {
            const string csv =
                "Identification,FirstName,LastName,BirthDate,Address,Phone,Email,EmergencyContactName,EmergencyContactPhone\n" +
                "0922222221,Ana,Pérez,1990-01-01,Av. 9 de Octubre 123 y Malecón,0991234567,ana@correo.com,María Pérez,0987654321\n" +
                "0922222222,Leo,Ruiz,2020-01-01,Av. 9 de Octubre 123 y Malecón,0991234567,leo@correo.com,María Pérez,0987654321\n" +
                "0922222223,Eva,Paz,1990-01-01,Av. 9 de Octubre 123 y Malecón,12345,eva@correo.com,María Pérez,0987654321\n" +
                "0922222221,Ivo,Sol,1990-01-01,Av. 9 de Octubre 123 y Malecón,0991234567,ivo@correo.com,María Pérez,0987654321\n" +
                "0922222224,Rosa,Luna,01/01/1990,Av. 9 de Octubre 123 y Malecón,0991234567,rosa@correo.com,María Pérez,0987654321\n";
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
            AbpSession.UserId = await CreateUserAsync(StaticRoleNames.Tenants.Advisor);
            var service = Resolve<IMemberImportService>();

            var result = await service.ImportAsync("socios.csv", bytes.Length, new MemoryStream(bytes));

            result.Total.ShouldBe(5);
            result.Succeeded.ShouldBe(1);
            result.Failed.ShouldBe(4);
            result.Errors.Select(e => (e.Row, e.Field)).ShouldBe(new[]
            {
                (3, "BirthDate"), (4, "Phone"), (5, "Identification"), (6, "BirthDate")
            });

            var ex = await Should.ThrowAsync<BusinessRuleException>(() =>
                service.ImportAsync("socios.xls", bytes.Length, new MemoryStream(bytes)));
            ex.Key.ShouldBe("ImportInvalidExtension");
        }
    }
}
