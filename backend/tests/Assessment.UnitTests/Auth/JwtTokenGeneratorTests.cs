using Assessment.Application.Auth;
using Assessment.Application.Auth.Contracts;
using Assessment.Infrastructure.Auth;
using Assessment.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Assessment.UnitTests.Auth
{
    public class JwtTokenGeneratorTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

        private readonly JwtOptions _options = new()
        {
            Key = "unit-tests-signing-key-0123456789abcdef",
            Issuer = "test-issuer",
            Audience = "test-audience"
        };

        [Theory]
        [InlineData(true, "Admin")]
        [InlineData(false, "Employee")]
        public void Generate_ContainsSubjectAndRoleClaims(bool isAdmin, string expectedRole)
        {
            var token = Read(Generate(new Employee { Id = 42, IsAdmin = isAdmin }));

            Assert.Equal("42", token.Subject);
            Assert.Equal(expectedRole, token.GetClaim("role").Value);
        }

        [Fact]
        public void Generate_ExpiresInEightHours()
        {
            var accessToken = Generate(new Employee { Id = 1 });
            var token = Read(accessToken);

            Assert.Equal(Now.UtcDateTime.AddHours(8), accessToken.ExpiresAt);
            Assert.Equal(DateTimeKind.Utc, accessToken.ExpiresAt.Kind);
            Assert.Equal(accessToken.ExpiresAt, token.ValidTo);
        }

        [Fact]
        public async Task Generate_ProducesTokenValidForConfiguredKeyIssuerAndAudience()
        {
            var accessToken = Generate(new Employee { Id = 1 });

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(accessToken.Value, new TokenValidationParameters
            {
                ValidIssuer = _options.Issuer,
                ValidAudience = _options.Audience,
                IssuerSigningKey = _options.CreateSigningKey(),
                ValidateLifetime = false
            });

            Assert.True(result.IsValid, result.Exception?.Message);
        }

        [Fact]
        public async Task Generate_TokenIsRejectedWithDifferentKey()
        {
            var accessToken = Generate(new Employee { Id = 1 });

            var result = await new JsonWebTokenHandler().ValidateTokenAsync(accessToken.Value, new TokenValidationParameters
            {
                ValidIssuer = _options.Issuer,
                ValidAudience = _options.Audience,
                IssuerSigningKey = new JwtOptions { Key = "another-signing-key-0123456789abcdef" }.CreateSigningKey(),
                ValidateLifetime = false
            });

            Assert.False(result.IsValid);
        }

        private AccessToken Generate(Employee employee) =>
            new JwtTokenGenerator(Options.Create(_options), new FixedTimeProvider(Now)).Generate(employee);

        private static JsonWebToken Read(AccessToken token) => new(token.Value);

        private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => now;
        }
    }
}
