using System;
using System.Linq;
using System.Security.Claims;
using Abp.Dependency;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace StarterKit.Project.Authentication.JwtBearer
{
    /// <summary>
    /// Emite el token de acceso como JWE anidado: JWT firmado (HS256) y cifrado
    /// (A256KW + A256CBC-HS512). El resultado tiene 5 partes y sus claims no se leen sin la clave.
    /// </summary>
    public class AccessTokenFactory : ITransientDependency
    {
        private const string SecurityStampClaim = "AspNet.Identity.SecurityStamp";

        private readonly TokenAuthConfiguration _configuration;

        public AccessTokenFactory(TokenAuthConfiguration configuration)
        {
            _configuration = configuration;
        }

        /// <summary>Crea el token a partir de la identidad de ABP y devuelve también su jti y su expiración (UTC).</summary>
        public (string Token, string Jti, DateTime Expires) Create(ClaimsIdentity identity)
        {
            // Claims mínimos: se omite el sello de seguridad (no se usa con JWT) para no inflar el token.
            var claims = identity.Claims.Where(c => c.Type != SecurityStampClaim).ToList();
            var nameIdClaim = claims.First(c => c.Type == ClaimTypes.NameIdentifier);

            var jti = Guid.NewGuid().ToString("N");
            claims.Add(new Claim(JwtRegisteredClaimNames.Sub, nameIdClaim.Value));
            claims.Add(new Claim(JwtRegisteredClaimNames.Jti, jti));

            var now = DateTime.UtcNow;
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = _configuration.Issuer,
                Audience = _configuration.Audience,
                Subject = new ClaimsIdentity(claims),
                NotBefore = now,
                IssuedAt = now,
                Expires = now.Add(_configuration.Expiration),
                SigningCredentials = _configuration.SigningCredentials,
                EncryptingCredentials = _configuration.EncryptingCredentials
            };

            return (new JsonWebTokenHandler().CreateToken(descriptor), jti, descriptor.Expires.Value);
        }
    }
}
