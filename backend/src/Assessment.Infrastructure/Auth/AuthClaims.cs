using Microsoft.IdentityModel.JsonWebTokens;

namespace Assessment.Infrastructure.Auth
{
    public static class AuthClaims
    {
        public const string Subject = JwtRegisteredClaimNames.Sub;
        public const string Role = "role";
    }
}
