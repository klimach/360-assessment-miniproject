using Assessment.Application.Assignments.Contracts;
using Assessment.Application.Cycles.Contracts;
using Assessment.Domain.Entities;

namespace Assessment.Application.Assignments
{
    public interface IAssignmentRepository
    {
        Task<Assignment?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<List<MyAssignmentItem>> ListActiveForReviewerAsync(int reviewerId, CancellationToken ct = default);
        Task<List<CycleAssignmentItem>> ListForCycleAsync(int cycleId, CancellationToken ct = default);
        Task<List<Assignment>> GetForRevieweeAsync(int cycleId, int revieweeId, CancellationToken ct = default);
        Task<List<Answer>> GetAnswersAsync(IReadOnlyCollection<int> assignmentIds, CancellationToken ct = default);
        void AddRange(IEnumerable<Assignment> assignments);
        void AddAnswers(IEnumerable<Answer> answers);
    }
}
