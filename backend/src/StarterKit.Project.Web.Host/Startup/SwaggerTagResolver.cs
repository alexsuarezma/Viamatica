using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace StarterKit.Project.Web.Host.Startup
{
    /// <summary>
    /// Agrupa los endpoints en Swagger por módulo (segmento <c>App.{Modulo}</c> del namespace del servicio).
    /// Lo que no está bajo <c>App</c> (plantilla, controllers) se agrupa por nombre de controller.
    /// </summary>
    public static class SwaggerTagResolver
    {
        private static readonly Regex ModuleRegex = new(@"\.App\.(?<module>[^.]+)\.", RegexOptions.Compiled);

        public static IList<string> Resolve(ApiDescription description)
        {
            if (description.ActionDescriptor is ControllerActionDescriptor controller)
            {
                var match = ModuleRegex.Match(controller.ControllerTypeInfo.Namespace + ".");
                if (match.Success)
                {
                    return new[] { match.Groups["module"].Value };
                }

                return new[] { controller.ControllerName };
            }

            return new[] { description.RelativePath };
        }
    }
}
