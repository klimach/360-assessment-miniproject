using Assessment.Application.Assignments.Contracts;
using Assessment.Application.Common.Exceptions;
using Assessment.Application.Cycles;
using Assessment.Application.Employees;
using Assessment.Application.Templates;
using Assessment.Domain.Enums;

namespace Assessment.Application.Assignments
{
    public class AssignmentService(
        IAssignmentRepository assignments,
        ICycleRepository cycles,
        IEmployeeRepository employees,
        ITemplateRepository templates)
    {
        public Task<List<MyAssignmentItem>> GetMyAsync(int employeeId, CancellationToken ct = default) =>
            assignments.ListActiveForReviewerAsync(employeeId, ct);

        public async Task<Questionnaire> GetQuestionnaireAsync(
            int employeeId, int assignmentId, CancellationToken ct = default)
        {
            var assignment = await assignments.GetByIdAsync(assignmentId, ct)
                ?? throw new NotFoundException($"Assignment {assignmentId} was not found.");

            if (assignment.ReviewerId != employeeId)
                throw new ForbiddenException("You do not have access to this assignment.");

            var cycle = await cycles.GetByIdAsync(assignment.CycleId, ct)
                ?? throw new InvalidOperationException($"Cycle {assignment.CycleId} was not found.");

            if (cycle.Status != CycleStatus.Active)
                throw new ConflictException("The cycle is not Active, so the questionnaire is not available.");

            var revieweeName = await employees.GetFullNameAsync(assignment.RevieweeId, ct)
                ?? throw new InvalidOperationException($"Employee {assignment.RevieweeId} was not found.");

            var questions = (await templates.GetQuestionResponsesAsync(cycle.TemplateId, ct))
                .Select(q => new QuestionnaireQuestion(q.Id, q.Order, q.Type, q.CompetencyName, q.Text))
                .ToList();

            return new Questionnaire(
                assignment.Id, revieweeName, assignment.Relation, assignment.SubmittedAt != null, questions);
        }
    }
}
