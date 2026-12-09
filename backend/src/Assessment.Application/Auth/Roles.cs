using Assessment.Domain.Entities;

namespace Assessment.Application.Auth
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Employee = "Employee";

        public static string Of(Employee employee) => employee.IsAdmin ? Admin : Employee;
    }
}
