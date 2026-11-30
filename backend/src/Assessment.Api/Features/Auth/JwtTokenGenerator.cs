using Assessment.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Assessment.Api.Features.Auth
{
    public record AccessToken(string Value, DateTime ExpiresAt);

    public class JwtTokenGenerator(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        private readonly JsonWebTokenHandler _handler = new();

        public AccessToken Generate(Employee employee)
        {
            var jwt = options.Value;
            var issuedAt = DateTimeOffset.FromUnixTimeSeconds(timeProvider.GetUtcNow().ToUnixTimeSeconds()).UtcDateTime;
            var expiresAt = issuedAt.Add(jwt.Lifetime);

            var token = _handler.CreateToken(new SecurityTokenDescriptor
            {
                Issuer = jwt.Issuer,
                Audience = jwt.Audience,
                IssuedAt = issuedAt,
                NotBefore = issuedAt,
                Expires = expiresAt,
                Claims = new Dictionary<string, object>
                {
                    [AuthClaims.Subject] = employee.Id.ToString(),
                    [AuthClaims.Role] = Roles.Of(employee)
                },
                SigningCredentials = new SigningCredentials(jwt.CreateSigningKey(), SecurityAlgorithms.HmacSha256)
            });

            return new AccessToken(token, expiresAt);
        }
    }
}
