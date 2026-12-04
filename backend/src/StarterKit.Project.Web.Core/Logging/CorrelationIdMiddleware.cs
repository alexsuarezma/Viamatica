using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Serilog.Context;

namespace StarterKit.Project.Logging
{
    /// <summary>
    /// Toma <c>X-Correlation-Id</c> de la request (o genera uno), lo devuelve en la respuesta
    /// y lo agrega al <c>LogContext</c> de Serilog como <c>CorrelationId</c>.
    /// Un valor entrante con formato no seguro (largo, caracteres raros) se descarta para evitar inyección en logs.
    /// </summary>
    public class CorrelationIdMiddleware
    {
        public const string HeaderName = "X-Correlation-Id";
        public const string ItemKey = "CorrelationId";

        private static readonly Regex SafeValue = new("^[A-Za-z0-9\\-_.:]{1,64}$", RegexOptions.Compiled);

        private readonly RequestDelegate _next;

        public CorrelationIdMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var incoming = context.Request.Headers[HeaderName].ToString();
            var correlationId = !string.IsNullOrEmpty(incoming) && SafeValue.IsMatch(incoming)
                ? incoming
                : Guid.NewGuid().ToString("N");

            context.Items[ItemKey] = correlationId;
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[HeaderName] = correlationId;
                return Task.CompletedTask;
            });

            using (LogContext.PushProperty(ItemKey, correlationId))
            {
                await _next(context);
            }
        }
    }
}
