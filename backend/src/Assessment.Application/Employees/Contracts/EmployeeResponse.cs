namespace Assessment.Application.Employees.Contracts
{
    public record EmployeeResponse(int Id, string FullName, string Email, int? ManagerId, string? ManagerName, bool IsAdmin);
}
