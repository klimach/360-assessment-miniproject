using System.ComponentModel.DataAnnotations;

namespace Assessment.Api.Features.Employees
{
    public record CreateEmployeeRequest(
        [Required, MaxLength(200)] string FullName,
        [Required, MaxLength(200), EmailAddress] string Email,
        [Required, MinLength(8)] string Password,
        int? ManagerId = null);
}
