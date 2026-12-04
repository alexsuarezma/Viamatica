using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shouldly;
using StarterKit.Project.Authentication.JwtBearer;
using Xunit;

namespace StarterKit.Project.Tests.App.Security
{
    /// <summary>
    /// Ante el handler sólo un JWE (firmado y cifrado) debe pasar: un JWS plano, un token sin firma
    /// y uno firmado con otro algoritmo se rechazan.
    /// </summary>
    public class JwtTokenValidation_Tests
    {
        // Claves aleatorias de cada ejecución; no son secretos del proyecto.
        private static readonly string SigningKeyText = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        private static readonly string EncryptionKeyText = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        private readonly TokenValidationParameters _parameters;
        private readonly SymmetricSecurityKey _signingKey;
        private readonly SymmetricSecurityKey _encryptionKey;

        public JwtTokenValidation_Tests()
        {
            var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Authentication:JwtBearer:SecurityKey"] = SigningKeyText,
                ["Authentication:JwtBearer:EncryptionKey"] = EncryptionKeyText,
                ["Authentication:JwtBearer:Issuer"] = "Project",
                ["Authentication:JwtBearer:Audience"] = "Project"
            }).Build();

            _parameters = JwtTokenValidation.CreateParameters(cfg);
            _signingKey = JwtKeyConfigurer.GetSigningKey(cfg);
            _encryptionKey = JwtKeyConfigurer.GetEncryptionKey(cfg);
        }

        private SecurityTokenDescriptor Descriptor(string signingAlgorithm = SecurityAlgorithms.HmacSha256, bool encrypt = false)
        {
            return new SecurityTokenDescriptor
            {
                Issuer = "Project",
                Audience = "Project",
                Subject = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "1") }),
                Expires = DateTime.UtcNow.AddMinutes(5),
                SigningCredentials = new SigningCredentials(_signingKey, signingAlgorithm),
                EncryptingCredentials = encrypt
                    ? new EncryptingCredentials(_encryptionKey, SecurityAlgorithms.Aes256KW, SecurityAlgorithms.Aes256CbcHmacSha512)
                    : null
            };
        }

        private Task<TokenValidationResult> ValidateAsync(string token)
        {
            return new JsonWebTokenHandler { MapInboundClaims = false }.ValidateTokenAsync(token, _parameters);
        }

        private static string Base64Url(string json) => Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(json));

        [Fact]
        public async Task Jwe_Should_Be_Valid_And_Reported_As_Encrypted()
        {
            var token = new JsonWebTokenHandler().CreateToken(Descriptor(encrypt: true));

            var result = await ValidateAsync(token);

            result.IsValid.ShouldBeTrue();
            JwtTokenValidation.IsEncrypted(result.SecurityToken).ShouldBeTrue();
        }

        [Fact]
        public async Task Plain_Jws_Signed_With_The_Same_Key_Should_Not_Be_Reported_As_Encrypted()
        {
            var token = new JsonWebTokenHandler().CreateToken(Descriptor(encrypt: false));
            token.Split('.').Length.ShouldBe(3);

            var result = await ValidateAsync(token);

            // El handler lo da por válido; AuthConfigurer lo rechaza con IsEncrypted == false.
            if (result.IsValid)
            {
                JwtTokenValidation.IsEncrypted(result.SecurityToken).ShouldBeFalse();
            }
        }

        [Fact]
        public async Task Unsigned_Token_With_Alg_None_Should_Be_Rejected()
        {
            var header = Base64Url("{\"alg\":\"none\",\"typ\":\"JWT\"}");
            var exp = DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds();
            var payload = Base64Url($"{{\"sub\":\"1\",\"iss\":\"Project\",\"aud\":\"Project\",\"exp\":{exp}}}");

            var result = await ValidateAsync($"{header}.{payload}.");

            result.IsValid.ShouldBeFalse();
        }

        [Fact]
        public async Task Jws_Signed_With_A_Disallowed_Algorithm_Should_Be_Rejected()
        {
            var token = new JsonWebTokenHandler().CreateToken(Descriptor(SecurityAlgorithms.HmacSha384));

            var result = await ValidateAsync(token);

            result.IsValid.ShouldBeFalse();
        }

        [Fact]
        public void Only_Expected_Algorithms_Are_Allowed()
        {
            JwtTokenValidation.AllowedAlgorithms.ShouldBe(new[]
            {
                SecurityAlgorithms.HmacSha256, SecurityAlgorithms.Aes256KW, SecurityAlgorithms.Aes256CbcHmacSha512
            });
            _parameters.ValidAlgorithms.ShouldBe(JwtTokenValidation.AllowedAlgorithms);
            _parameters.RequireSignedTokens.ShouldBeTrue();
        }
    }
}
