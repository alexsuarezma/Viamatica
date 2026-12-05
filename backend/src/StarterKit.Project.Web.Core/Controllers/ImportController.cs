using System.Threading.Tasks;
using Abp.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StarterKit.Project.App.Members.Members.Import;
using StarterKit.Project.App.Security.Users.Import;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.Import;
using StarterKit.Project.Authorization;

namespace StarterKit.Project.Controllers
{
    /// <summary>
    /// Carga masiva (contrato §7.2): recibe el archivo <c>multipart/form-data</c> (campo <c>file</c>) y delega en los servicios
    /// de importación, que validan extensión, tamaño y filas. Los errores de negocio salen como 400 por el filtro global.
    /// </summary>
    [Route("api/import")]
    public class ImportController : ProjectControllerBase
    {
        /// <summary>Por encima del máximo del negocio (5 MB) para responder con el mensaje localizado y no con un 413.</summary>
        private const long RequestLimitBytes = 2 * ImportSpreadsheet.MaxFileSizeBytes;

        private readonly IUserImportService _userImportService;
        private readonly IMemberImportService _memberImportService;

        /// <summary>Recibe los servicios de importación de usuarios y socios.</summary>
        public ImportController(IUserImportService userImportService, IMemberImportService memberImportService)
        {
            _userImportService = userImportService;
            _memberImportService = memberImportService;
        }

        /// <summary>Importa usuarios desde un .xlsx o .csv (campo <c>file</c>).</summary>
        [HttpPost("users")]
        [AbpMvcAuthorize(PermissionNames.Pages_Security_Users_Import)]
        [RequestSizeLimit(RequestLimitBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = RequestLimitBytes)]
        public async Task<ImportResultDto> ImportUsers(IFormFile file)
        {
            EnsureFile(file);
            await using var stream = file.OpenReadStream();
            return await _userImportService.ImportAsync(file.FileName, file.Length, stream);
        }

        /// <summary>Plantilla de usuarios (<c>format=xlsx|csv</c>).</summary>
        [HttpGet("users/template")]
        [AbpMvcAuthorize(PermissionNames.Pages_Security_Users_Import)]
        public IActionResult GetUsersTemplate(string format = "xlsx")
        {
            var parsed = ParseFormat(format);
            return Template(_userImportService.GetTemplate(parsed), parsed, "plantilla-usuarios");
        }

        /// <summary>Importa socios desde un .xlsx o .csv (campo <c>file</c>).</summary>
        [HttpPost("members")]
        [AbpMvcAuthorize(PermissionNames.Pages_Members_Members_Import)]
        [RequestSizeLimit(RequestLimitBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = RequestLimitBytes)]
        public async Task<ImportResultDto> ImportMembers(IFormFile file)
        {
            EnsureFile(file);
            await using var stream = file.OpenReadStream();
            return await _memberImportService.ImportAsync(file.FileName, file.Length, stream);
        }

        /// <summary>Plantilla de socios (<c>format=xlsx|csv</c>).</summary>
        [HttpGet("members/template")]
        [AbpMvcAuthorize(PermissionNames.Pages_Members_Members_Import)]
        public IActionResult GetMembersTemplate(string format = "xlsx")
        {
            var parsed = ParseFormat(format);
            return Template(_memberImportService.GetTemplate(parsed), parsed, "plantilla-socios");
        }

        private static void EnsureFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                throw new BusinessRuleException("Import.EmptyFile");
            }
        }

        private static ImportFileFormat ParseFormat(string format) =>
            ImportSpreadsheet.ParseExtension("." + format) ?? throw new BusinessRuleException("ImportInvalidExtension");

        private FileContentResult Template(byte[] content, ImportFileFormat format, string name) =>
            File(content, ImportSpreadsheet.ContentType(format), name + ImportSpreadsheet.Extension(format));
    }
}
