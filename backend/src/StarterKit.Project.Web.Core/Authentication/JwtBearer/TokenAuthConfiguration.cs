using System;
using Microsoft.IdentityModel.Tokens;

namespace StarterKit.Project.Authentication.JwtBearer
{
    public class TokenAuthConfiguration
    {
        public SymmetricSecurityKey SecurityKey { get; set; }

        public SymmetricSecurityKey EncryptionKey { get; set; }

        public string Issuer { get; set; }

        public string Audience { get; set; }

        public SigningCredentials SigningCredentials { get; set; }

        /// <summary>Cifrado del token (JWE): A256KW + A256CBC-HS512.</summary>
        public EncryptingCredentials EncryptingCredentials { get; set; }

        public TimeSpan Expiration { get; set; }
    }
}
