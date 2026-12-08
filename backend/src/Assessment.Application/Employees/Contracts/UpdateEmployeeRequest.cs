using System.ComponentModel.DataAnnotations;

namespace Assessment.Application.Employees.Contracts
{
    public record UpdateEmployeeRequest(
        [Required, MaxLength(200)] string FullName,
        [Required, MaxLength(200), EmailAddress] string Email,
        string? Password = null,
        int? ManagerId = null);
}
