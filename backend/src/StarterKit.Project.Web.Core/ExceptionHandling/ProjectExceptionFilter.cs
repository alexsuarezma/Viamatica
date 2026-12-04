using Abp.AspNetCore.Configuration;
using Abp.AspNetCore.Mvc.ExceptionHandling;
using Abp.UI;
using Abp.Web.Configuration;
using Abp.Web.Models;
using Microsoft.AspNetCore.Mvc.Filters;

namespace StarterKit.Project.Web.ExceptionHandling
{
    /// <summary>
    /// Reglas de negocio (<see cref="UserFriendlyException"/>, incluida <c>BusinessRuleException</c>) responden <b>400</b> en vez
    /// del 500 de ABP, para distinguirlas de fallas del servidor (contrato v1, decisión G2). El resto igual que ABP.
    /// </summary>
    public class ProjectExceptionFilter : AbpExceptionFilter
    {
        public ProjectExceptionFilter(
            IErrorInfoBuilder errorInfoBuilder,
            IAbpAspNetCoreConfiguration configuration,
            IAbpWebCommonModuleConfiguration abpWebCommonModuleConfiguration)
            : base(errorInfoBuilder, configuration, abpWebCommonModuleConfiguration)
        {
        }

        protected override int GetStatusCode(ExceptionContext context, bool wrapOnError)
        {
            if (wrapOnError && context.Exception is UserFriendlyException)
            {
                return 400;
            }

            return base.GetStatusCode(context, wrapOnError);
        }
    }
}
