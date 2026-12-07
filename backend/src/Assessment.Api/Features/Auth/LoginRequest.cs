using System.ComponentModel.DataAnnotations;

namespace Assessment.Api.Features.Auth
{
    public record LoginRequest(
        [Required, EmailAddress, MaxLength(200)] string Email,
        [Required] string Password);
}
