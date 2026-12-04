using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shouldly;
using StarterKit.Project.Authentication.JwtBearer;
using Xunit;

namespace StarterKit.Project.Tests.App.Security
{
    public class AccessTokenFactory_Tests
    {
        // Claves aleatorias generadas en cada ejecución; no son secretos del proyecto.
        private static readonly string SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        private static readonly string EncryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        private static IConfiguration BuildConfig(string securityKey, string encryptionKey, string minutes = null)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Authentication:JwtBearer:SecurityKey"] = securityKey,
                ["Authentication:JwtBearer:EncryptionKey"] = encryptionKey,
                ["Authentication:JwtBearer:ExpirationMinutes"] = minutes
            }).Build();
        }

        private static (AccessTokenFactory Factory, TokenAuthConfiguration Config) BuildFactory()
        {
            var cfg = BuildConfig(SigningKey, EncryptionKey, "30");
            var config = new TokenAuthConfiguration
            {
                SecurityKey = JwtKeyConfigurer.GetSigningKey(cfg),
                EncryptionKey = JwtKeyConfigurer.GetEncryptionKey(cfg),
                Issuer = "Project",
                Audience = "Project",
                Expiration = JwtKeyConfigurer.GetExpiration(cfg)
            };
            config.SigningCredentials = new SigningCredentials(config.SecurityKey, SecurityAlgorithms.HmacSha256);
            config.EncryptingCredentials = new EncryptingCredentials(
                config.EncryptionKey, SecurityAlgorithms.Aes256KW, SecurityAlgorithms.Aes256CbcHmacSha512);
            return (new AccessTokenFactory(config), config);
        }

        [Fact]
        public async Task Token_Should_Be_A_Five_Part_Jwe_That_Validates_With_The_Keys()
        {
            var (factory, config) = BuildFactory();
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "42"),
                new Claim(ClaimTypes.Name, "usuario.demo01"),
                new Claim(ClaimTypes.Role, "Asesor"),
                new Claim("AspNet.Identity.SecurityStamp", "stamp")
            });

            var (token, jti, _) = factory.Create(identity);

            token.Split('.').Length.ShouldBe(5);
            token.ShouldNotContain("usuario.demo01");

            var result = await new JsonWebTokenHandler { MapInboundClaims = false }.ValidateTokenAsync(token, new TokenValidationParameters
            {
                IssuerSigningKey = config.SecurityKey,
                TokenDecryptionKey = config.EncryptionKey,
                ValidIssuer = "Project",
                ValidAudience = "Project",
                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role,
                ClockSkew = TimeSpan.Zero
            });

            result.IsValid.ShouldBeTrue();
            var principal = new ClaimsPrincipal(result.ClaimsIdentity);
            principal.FindFirst(ClaimTypes.NameIdentifier)?.Value.ShouldBe("42");
            principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value.ShouldBe(jti);
            principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value.ShouldBe("42");
            principal.IsInRole("Asesor").ShouldBeTrue();
            principal.FindFirst("AspNet.Identity.SecurityStamp").ShouldBeNull();
        }

        [Fact]
        public async Task Token_Should_Not_Validate_With_A_Different_Decryption_Key()
        {
            var (factory, config) = BuildFactory();
            var (token, _, _) = factory.Create(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "1") }));

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
            {
                IssuerSigningKey = config.SecurityKey,
                TokenDecryptionKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32)),
                ValidIssuer = "Project",
                ValidAudience = "Project"
            });

            result.IsValid.ShouldBeFalse();
        }

        [Fact]
        public void Expiration_Should_Come_From_Configuration_And_Default_To_60_Minutes()
        {
            JwtKeyConfigurer.GetExpiration(BuildConfig(SigningKey, EncryptionKey, "30")).ShouldBe(TimeSpan.FromMinutes(30));
            JwtKeyConfigurer.GetExpiration(BuildConfig(SigningKey, EncryptionKey)).ShouldBe(TimeSpan.FromMinutes(60));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("corta")]
        public void Short_Or_Missing_SecurityKey_Should_Fail_At_Startup(string key)
        {
            Should.Throw<InvalidOperationException>(() => JwtKeyConfigurer.GetSigningKey(BuildConfig(key, EncryptionKey)));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("no-es-base64!!")]
        [InlineData("AAAA")] // base64 válido pero de 3 bytes
        public void Invalid_EncryptionKey_Should_Fail_At_Startup(string key)
        {
            var ex = Should.Throw<InvalidOperationException>(() => JwtKeyConfigurer.GetEncryptionKey(BuildConfig(SigningKey, key)));
            if (!string.IsNullOrEmpty(key))
            {
                ex.Message.ShouldNotContain(key); // nunca revela el valor
            }
        }
    }
}
