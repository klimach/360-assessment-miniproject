using System.ComponentModel.DataAnnotations;

namespace Assessment.Application.Auth.Contracts
{
    public record LoginRequest(
        [Required, EmailAddress, MaxLength(200)] string Email,
        [Required] string Password);
}
