using Assessment.Domain.Entities;

namespace Assessment.Api.Features.Cycles
{
    public interface IAssignmentMatrixGenerator
    {
        IReadOnlyList<Assignment> Generate(int cycleId, IEnumerable<Employee> employees);
    }
}
