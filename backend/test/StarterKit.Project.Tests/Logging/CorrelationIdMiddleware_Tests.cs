using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Shouldly;
using StarterKit.Project.Logging;
using Xunit;

namespace StarterKit.Project.Tests.Logging
{
    public class CorrelationIdMiddleware_Tests
    {
        private static async Task<(DefaultHttpContext Context, string Seen)> RunAsync(string incoming)
        {
            var context = new DefaultHttpContext();
            if (incoming != null)
            {
                context.Request.Headers[CorrelationIdMiddleware.HeaderName] = incoming;
            }

            string seen = null;
            var middleware = new CorrelationIdMiddleware(ctx =>
            {
                seen = ctx.Items[CorrelationIdMiddleware.ItemKey] as string;
                return Task.CompletedTask;
            });

            await middleware.InvokeAsync(context);
            return (context, seen);
        }

        [Fact]
        public async Task Genera_un_id_si_no_viene_en_la_request()
        {
            var (_, seen) = await RunAsync(null);
            seen.ShouldNotBeNullOrWhiteSpace();
        }

        [Fact]
        public async Task Conserva_el_id_entrante_valido()
        {
            var (_, seen) = await RunAsync("abc-123");
            seen.ShouldBe("abc-123");
        }

        [Fact]
        public async Task Descarta_un_id_entrante_inseguro()
        {
            var (_, seen) = await RunAsync("mal\r\nLinea falsa");
            seen.ShouldNotBe("mal\r\nLinea falsa");
            seen.ShouldNotBeNullOrWhiteSpace();
        }
    }
}
