using Abp.Domain.Services;
using Abp.Linq;

namespace StarterKit.Project.App.Shared.Domain
{
    /// <summary>
    /// Base de los managers. Ejecuta consultas async (p. ej. <c>GetAllIncluding(...)</c> + <c>FirstOrDefaultAsync</c>) con
    /// <see cref="IAsyncQueryableExecuter"/>, para que Core no dependa de EF Core.
    /// </summary>
    public abstract class ProjectDomainServiceBase : DomainService
    {
        /// <summary>Inyección por propiedad (Castle); EF Core registra su implementación.</summary>
        public IAsyncQueryableExecuter AsyncQueryableExecuter { get; set; } = NullAsyncQueryableExecuter.Instance;

        protected ProjectDomainServiceBase()
        {
            LocalizationSourceName = ProjectConsts.LocalizationSourceName;
        }
    }
}
