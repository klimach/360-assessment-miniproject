using Assessment.Domain.Entities;

namespace Assessment.Application.Cycles
{
    public interface IAssignmentMatrixGenerator
    {
        IReadOnlyList<Assignment> Generate(int cycleId, IEnumerable<Employee> employees);
    }
}
