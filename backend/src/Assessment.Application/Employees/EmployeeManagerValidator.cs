using Assessment.Application.Common.Exceptions;

namespace Assessment.Application.Employees
{
    public class EmployeeManagerValidator(IEmployeeRepository employees)
    {
        public async Task ValidateManagerAsync(int? employeeId, int? managerId, CancellationToken ct)
        {
            if (managerId is null) return;

            if (managerId == employeeId)
                throw new ValidationException("ManagerId", "Employee cannot be their own manager.");

            var managerIsAdmin = await employees.IsAdminAsync(managerId.Value, ct)
                ?? throw new ValidationException("ManagerId", "Manager was not found.");

            if (managerIsAdmin)
                throw new ValidationException("ManagerId", "Admin cannot be a manager.");

            if (employeeId is not null)
                await EnsureNoCycleAsync(employeeId.Value, managerId.Value, ct);
        }

        private async Task EnsureNoCycleAsync(int employeeId, int newManagerId, CancellationToken ct)
        {
            var managerOf = await employees.GetManagerMapAsync(ct);

            var visited = new HashSet<int>();
            int? current = newManagerId;

            while (current is not null)
            {
                if (current == employeeId)
                    throw new ValidationException("ManagerId",
                        "The new manager is a direct or indirect subordinate of this employee.");

                if (!visited.Add(current.Value)) break;
                current = managerOf.GetValueOrDefault(current.Value);
            }
        }
    }
}
