using Assessment.Application.Employees.Contracts;
using Assessment.Domain.Entities;

namespace Assessment.Application.Employees
{
    public interface IEmployeeRepository
    {
        Task<List<EmployeeResponse>> ListAsync(CancellationToken ct = default);
        Task<EmployeeResponse?> GetResponseAsync(int id, CancellationToken ct = default);
        Task<List<Employee>> GetAllAsync(CancellationToken ct = default);
        Task<Employee?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<Employee?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task<string?> GetFullNameAsync(int id, CancellationToken ct = default);
        Task<bool?> IsAdminAsync(int id, CancellationToken ct = default);
        Task<bool> EmailExistsAsync(string email, int? exceptId, CancellationToken ct = default);
        Task<Dictionary<int, int?>> GetManagerMapAsync(CancellationToken ct = default);
        void Add(Employee employee);
    }
}
