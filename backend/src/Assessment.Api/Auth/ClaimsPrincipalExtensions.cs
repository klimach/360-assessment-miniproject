using Assessment.Infrastructure.Auth;
using System.Security.Claims;

namespace Assessment.Api.Auth
{
    public static class ClaimsPrincipalExtensions
    {
        public static int GetEmployeeId(this ClaimsPrincipal user)
        {
            var value = user.FindFirstValue(AuthClaims.Subject);

            return int.TryParse(value, out var id)
                ? id
                : throw new InvalidOperationException("The token does not contain a valid employee id.");
        }
    }
}
