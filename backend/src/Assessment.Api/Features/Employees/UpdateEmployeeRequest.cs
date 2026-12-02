using System.ComponentModel.DataAnnotations;

namespace Assessment.Api.Features.Employees
{
    public record UpdateEmployeeRequest(
        [Required, MaxLength(200)] string FullName,
        [Required, MaxLength(200), EmailAddress] string Email,
        string? Password = null,
        int? ManagerId = null);
}
