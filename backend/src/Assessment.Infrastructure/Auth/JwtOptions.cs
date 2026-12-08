using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Assessment.Infrastructure.Auth
{
    public class JwtOptions
    {
        public const string SectionName = "Jwt";

        [Required, MinLength(32)]
        public string Key { get; set; } = null!;

        [Required]
        public string Issuer { get; set; } = null!;

        [Required]
        public string Audience { get; set; } = null!;

        public TimeSpan Lifetime { get; set; } = TimeSpan.FromHours(8);

        public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(Key));
    }
}
