using System;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Abp.AspNetCore;
using Abp.AspNetCore.Configuration;
using Abp.AspNetCore.SignalR;
using Abp.Configuration.Startup;
using Abp.Modules;
using Abp.Reflection.Extensions;
using Abp.Zero.Configuration;
using StarterKit.Project.Authentication.JwtBearer;
using StarterKit.Project.Configuration;
using StarterKit.Project.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.ApplicationParts;

namespace StarterKit.Project
{
    [DependsOn(
         typeof(ProjectApplicationModule),
         typeof(ProjectEntityFrameworkModule),
         typeof(AbpAspNetCoreModule)
        ,typeof(AbpAspNetCoreSignalRModule)
     )]
    public class ProjectWebCoreModule : AbpModule
    {
        private readonly IWebHostEnvironment _env;
        private readonly IConfigurationRoot _appConfiguration;

        public ProjectWebCoreModule(IWebHostEnvironment env)
        {
            _env = env;
            _appConfiguration = env.GetAppConfiguration();
        }

        public override void PreInitialize()
        {
            Configuration.DefaultNameOrConnectionString = _appConfiguration.GetConnectionString(
                ProjectConsts.ConnectionStringName
            );

            // Use database for language management
            Configuration.Modules.Zero().LanguageManagement.EnableDbLocalization();

            Configuration.Modules.AbpAspNetCore()
                 .CreateControllersForAppServices(
                     typeof(ProjectApplicationModule).GetAssembly()
                 );

            ConfigureTokenAuth();

            // SMTP desde configuración/variables de entorno (Smtp__*) por encima de lo guardado en BD.
            IocManager.IocContainer.Register(
                Castle.MicroKernel.Registration.Component.For<SmtpSettingOverrides>()
                    .Instance(SmtpSettingOverrides.FromConfiguration(_appConfiguration)));
            Configuration.ReplaceService<Abp.Configuration.ISettingStore, ConfigurationSettingStore>(Abp.Dependency.DependencyLifeStyle.Transient);

            // Reglas de negocio → HTTP 400 (contrato v1).
            Configuration.ReplaceService<Abp.AspNetCore.Mvc.ExceptionHandling.AbpExceptionFilter, StarterKit.Project.Web.ExceptionHandling.ProjectExceptionFilter>(
                Abp.Dependency.DependencyLifeStyle.Transient);
        }

        private void ConfigureTokenAuth()
        {
            IocManager.Register<TokenAuthConfiguration>();
            var tokenAuthConfig = IocManager.Resolve<TokenAuthConfiguration>();

            tokenAuthConfig.SecurityKey = JwtKeyConfigurer.GetSigningKey(_appConfiguration);
            tokenAuthConfig.EncryptionKey = JwtKeyConfigurer.GetEncryptionKey(_appConfiguration);
            tokenAuthConfig.Issuer = _appConfiguration["Authentication:JwtBearer:Issuer"];
            tokenAuthConfig.Audience = _appConfiguration["Authentication:JwtBearer:Audience"];
            tokenAuthConfig.SigningCredentials = new SigningCredentials(tokenAuthConfig.SecurityKey, SecurityAlgorithms.HmacSha256);
            tokenAuthConfig.EncryptingCredentials = new EncryptingCredentials(
                tokenAuthConfig.EncryptionKey, SecurityAlgorithms.Aes256KW, SecurityAlgorithms.Aes256CbcHmacSha512);
            tokenAuthConfig.Expiration = JwtKeyConfigurer.GetExpiration(_appConfiguration);
        }

        public override void Initialize()
        {
            IocManager.RegisterAssemblyByConvention(typeof(ProjectWebCoreModule).GetAssembly());
        }

        public override void PostInitialize()
        {
            // Zona horaria de negocio (App:BusinessTimeZone)
            IocManager.Resolve<App.Shared.Time.BusinessClockOptions>().TimeZoneId =
                _appConfiguration[App.Shared.Time.BusinessClockOptions.ConfigurationKey] ?? App.Shared.Time.BusinessClockOptions.DefaultTimeZoneId;

            IocManager.Resolve<ApplicationPartManager>()
                .AddApplicationPartsIfNotAddedBefore(typeof(ProjectWebCoreModule).Assembly);
        }
    }
}
