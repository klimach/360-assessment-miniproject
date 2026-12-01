using System.ComponentModel.DataAnnotations;

namespace Assessment.Api.Features.Auth
{
    public class LoginRateLimitOptions
    {
        public const string SectionName = "LoginRateLimit";

        [Range(1, int.MaxValue)]
        public int PermitLimit { get; set; } = 5;

        public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);
    }
}
