namespace Assessment.Api.Features.Employees
{
    public record EmployeeResponse(int Id, string FullName, string Email, int? ManagerId, string? ManagerName, bool IsAdmin);
}
