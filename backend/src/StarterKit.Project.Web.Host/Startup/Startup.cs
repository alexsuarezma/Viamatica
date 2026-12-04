using System;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Castle.Facilities.Logging;
using Abp.AspNetCore;
using Abp.AspNetCore.Mvc.Antiforgery;
using Castle.Services.Logging.SerilogIntegration;
using Serilog;
using StarterKit.Project.Logging;
using Abp.Runtime.Session;
using Microsoft.AspNetCore.Http;
using Abp.Extensions;
using StarterKit.Project.Configuration;
using StarterKit.Project.Identity;
using Abp.AspNetCore.SignalR.Hubs;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;
using System.IO;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StarterKit.Project;
using System.Text.Json;
using System.Threading.Tasks;

namespace StarterKit.Project.Web.Host.Startup
{
    public class Startup
    {
        private const string _defaultCorsPolicyName = "localhost";

        private const string _apiVersion = "v1";

        private readonly IConfigurationRoot _appConfiguration;
        private readonly IWebHostEnvironment _hostingEnvironment;

        public Startup(IWebHostEnvironment env)
        {
            _hostingEnvironment = env;
            _appConfiguration = env.GetAppConfiguration();
        }

        public void ConfigureServices(IServiceCollection services)
        {
            //MVC
            services.AddControllersWithViews(options =>
            {
                options.Filters.Add(new AbpAutoValidateAntiforgeryTokenAttribute());
            });

            IdentityRegistrar.Register(services);
            AuthConfigurer.Configure(services, _appConfiguration);

            services.AddSignalR();

            ConfigureForwardedHeaders(services);

            // /health: sólo comprueba que PostgreSQL responde; el detalle no sale en la respuesta.
            services.AddHealthChecks()
                .AddNpgSql(
                    _appConfiguration.GetConnectionString(ProjectConsts.ConnectionStringName),
                    name: "postgres",
                    failureStatus: HealthStatus.Unhealthy,
                    timeout: TimeSpan.FromSeconds(5));

            // Configure CORS for angular2 UI
            services.AddCors(
                options => options.AddPolicy(
                    _defaultCorsPolicyName,
                    builder => builder
                        .WithOrigins(
                            // App:CorsOrigins in appsettings.json can contain more than one address separated by comma.
                            // También por variable de entorno App__CorsOrigins.
                            (_appConfiguration["App:CorsOrigins"] ?? string.Empty)
                                .Split(",", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                .Select(o => o.RemovePostFix("/"))
                                .ToArray()
                        )
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials()
                        .WithExposedHeaders(CorrelationIdMiddleware.HeaderName)
                )
            );

            // Swagger - Enable this line and the related lines in Configure method to enable swagger UI
            ConfigureSwagger(services);

            // Configure Abp and Dependency Injection
            services.AddAbpWithoutCreatingServiceProvider<ProjectWebHostModule>(
                // El ILogger de ABP/Castle escribe en Serilog
                options => options.IocManager.IocContainer.AddFacility<LoggingFacility>(
                    f => f.LogUsing(new SerilogFactory(Log.Logger))
                )
            );
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, ILoggerFactory loggerFactory)
        {
            app.UseForwardedHeaders(); // IP/esquema reales detrás de nginx (antes de todo lo que lee RemoteIpAddress)

            app.UseMiddleware<CorrelationIdMiddleware>(); // X-Correlation-Id + LogContext

            // Un log por request (sin cuerpos), enriquecido con usuario, tenant e IP.
            app.UseSerilogRequestLogging(options =>
            {
                options.GetLevel = (httpContext, elapsed, ex) =>
                    ex != null || httpContext.Response.StatusCode >= 500
                        ? Serilog.Events.LogEventLevel.Error
                        : IsNoisyPath(httpContext.Request.Path)
                            ? Serilog.Events.LogEventLevel.Debug
                            : Serilog.Events.LogEventLevel.Information;

                options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
                {
                    var session = httpContext.RequestServices.GetService<IAbpSession>();
                    diagnosticContext.Set("CorrelationId", httpContext.Items[CorrelationIdMiddleware.ItemKey]);
                    diagnosticContext.Set("UserId", session?.UserId);
                    diagnosticContext.Set("TenantId", session?.TenantId);
                    diagnosticContext.Set("ClientIp", httpContext.Connection.RemoteIpAddress?.ToString());
                };
            });

            app.UseAbp(options => { options.UseAbpRequestLocalization = false; }); // Initializes ABP framework.

            app.UseCors(_defaultCorsPolicyName); // Enable CORS!

            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseAbpRequestLocalization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapHub<AbpCommonHub>("/signalr");
                endpoints.MapHealthChecks("/health", new HealthCheckOptions
                {
                    ResponseWriter = WriteHealthResponse
                }).AllowAnonymous();
                endpoints.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
                endpoints.MapControllerRoute("defaultWithArea", "{area}/{controller=Home}/{action=Index}/{id?}");
            });

            // Enable middleware to serve generated Swagger as a JSON endpoint
            app.UseSwagger(c => { c.RouteTemplate = "swagger/{documentName}/swagger.json"; });

            // Enable middleware to serve swagger-ui assets (HTML, JS, CSS etc.)
            app.UseSwaggerUI(options =>
            {
                // specifying the Swagger JSON endpoint.
                options.SwaggerEndpoint($"/swagger/{_apiVersion}/swagger.json", $"Project API {_apiVersion}");
                options.IndexStream = () => Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream("StarterKit.Project.Web.Host.wwwroot.swagger.ui.index.html");
                options.DisplayRequestDuration(); // Controls the display of the request duration (in milliseconds) for "Try it out" requests.
            }); // URL: /swagger
        }

        /// <summary>
        /// Honra X-Forwarded-For / X-Forwarded-Proto sólo de proxies de confianza.
        /// <c>App:ForwardedHeaders:KnownProxies</c> (IPs) y <c>App:ForwardedHeaders:KnownNetworks</c> (CIDR) separados por coma;
        /// si ambos están vacíos sólo se confía en loopback. Valores inválidos detienen el arranque con un error claro.
        /// </summary>
        private void ConfigureForwardedHeaders(IServiceCollection services)
        {
            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.KnownProxies.Clear();
                options.KnownNetworks.Clear();

                var proxies = SplitList(_appConfiguration["App:ForwardedHeaders:KnownProxies"]);
                var networks = SplitList(_appConfiguration["App:ForwardedHeaders:KnownNetworks"]);

                // Por defecto sólo loopback; en Docker/nginx hay que declarar la red (KnownNetworks) explícitamente.
                if (proxies.Length == 0 && networks.Length == 0)
                {
                    proxies = new[] { "127.0.0.1", "::1" };
                }

                foreach (var proxy in proxies)
                {
                    if (!IPAddress.TryParse(proxy, out var address))
                    {
                        throw new InvalidOperationException(
                            $"App:ForwardedHeaders:KnownProxies contiene un valor que no es una IP válida: '{proxy}'.");
                    }

                    options.KnownProxies.Add(address);
                }

                foreach (var network in networks)
                {
                    var parts = network.Split('/');
                    if (parts.Length != 2
                        || !IPAddress.TryParse(parts[0], out var prefix)
                        || !int.TryParse(parts[1], out var length)
                        || length < 0
                        || length > (prefix.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? 128 : 32))
                    {
                        throw new InvalidOperationException(
                            $"App:ForwardedHeaders:KnownNetworks contiene un valor que no es CIDR válido (ej. 172.16.0.0/12): '{network}'.");
                    }

                    options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(prefix, length));
                }
            });
        }

        private static Task WriteHealthResponse(HttpContext context, HealthReport report)
        {
            context.Response.ContentType = "application/json";
            return context.Response.WriteAsync(JsonSerializer.Serialize(new { status = report.Status.ToString() }));
        }

        private static string[] SplitList(string value) =>
            (value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        private static bool IsNoisyPath(PathString path) =>
            path.StartsWithSegments("/swagger") || path.StartsWithSegments("/health") || path.StartsWithSegments("/signalr");

        private void ConfigureSwagger(IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                // Fechas de negocio como texto yyyy-MM-dd (contrato v1): sin "format: date", NSwag las genera como string.
                options.MapType<DateOnly>(() => new OpenApiSchema { Type = "string", Pattern = "^\\d{4}-\\d{2}-\\d{2}$", Example = new Microsoft.OpenApi.Any.OpenApiString("2026-12-04") });
                options.MapType<DateOnly?>(() => new OpenApiSchema { Type = "string", Nullable = true, Pattern = "^\\d{4}-\\d{2}-\\d{2}$" });

                options.SwaggerDoc(_apiVersion, new OpenApiInfo
                {
                    Version = _apiVersion,
                    Title = "Project API",
                    Description = "Project",
                    // uncomment if needed TermsOfService = new Uri("https://example.com/terms"),
                    Contact = new OpenApiContact
                    {
                        Name = "Project",
                        Email = string.Empty,
                        Url = new Uri("https://twitter.com/aspboilerplate"),
                    },
                    License = new OpenApiLicense
                    {
                        Name = "MIT License",
                        Url = new Uri("https://github.com/aspnetboilerplate/aspnetboilerplate/blob/dev/LICENSE"),
                    }
                });
                options.DocInclusionPredicate((docName, description) => true);

                // Esquema Bearer: pegar el token (JWE) en "Authorize"
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "Token de acceso (JWE) devuelto por TokenAuth/Authenticate. Se envía como \"Authorization: Bearer {token}\".",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer"
                });
                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                        },
                        Array.Empty<string>()
                    }
                });

                // Tags por módulo: App/{Modulo} del namespace; la plantilla (Users, Roles...) y los controllers, por nombre.
                options.TagActionsBy(SwaggerTagResolver.Resolve);

                //add summaries to swagger
                bool canShowSummaries = _appConfiguration.GetValue<bool>("Swagger:ShowSummaries");
                if (canShowSummaries)
                {
                    var hostXmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                    var hostXmlPath = Path.Combine(AppContext.BaseDirectory, hostXmlFile);
                    options.IncludeXmlComments(hostXmlPath);

                    var applicationXml = $"StarterKit.Project.Application.xml";
                    var applicationXmlPath = Path.Combine(AppContext.BaseDirectory, applicationXml);
                    options.IncludeXmlComments(applicationXmlPath);

                    var webCoreXmlFile = $"StarterKit.Project.Web.Core.xml";
                    var webCoreXmlPath = Path.Combine(AppContext.BaseDirectory, webCoreXmlFile);
                    options.IncludeXmlComments(webCoreXmlPath);
                }
            });
        }
    }
}
