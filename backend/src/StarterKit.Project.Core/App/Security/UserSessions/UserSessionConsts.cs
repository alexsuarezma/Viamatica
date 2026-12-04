namespace StarterKit.Project.App.Security.UserSessions
{
    public static class UserSessionConsts
    {
        /// <summary>Claim con el id del token (igual a JwtRegisteredClaimNames.Jti; un test lo verifica).</summary>
        public const string JtiClaimType = "jti";

        public const int MaxJtiLength = 64;
        public const int MaxClientIpLength = 64;
        public const int MaxUserAgentLength = 256;
    }
}
