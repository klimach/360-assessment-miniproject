using Assessment.Application.Auth;
using Assessment.Infrastructure.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Assessment.Api.Auth
{
    public static class AuthenticationExtensions
    {
        public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
            services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
                {
                    var jwt = jwtOptions.Value;
                    bearer.MapInboundClaims = false;
                    bearer.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidIssuer = jwt.Issuer,
                        ValidAudience = jwt.Audience,
                        IssuerSigningKey = jwt.CreateSigningKey(),
                        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                        ValidateIssuerSigningKey = true,
                        NameClaimType = AuthClaims.Subject,
                        RoleClaimType = AuthClaims.Role,
                        ClockSkew = TimeSpan.FromSeconds(30)
                    };
                });

            return services;
        }

        public static IServiceCollection AddRoleAuthorization(this IServiceCollection services)
        {
            services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
                .AddPolicy(Policies.Admin, policy => policy.RequireAuthenticatedUser().RequireClaim(AuthClaims.Role, Roles.Admin))
                .AddPolicy(Policies.Employee, policy => policy.RequireAuthenticatedUser().RequireClaim(AuthClaims.Role, Roles.Employee));

            return services;
        }
    }
}
