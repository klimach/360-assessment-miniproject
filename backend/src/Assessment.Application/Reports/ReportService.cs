using Assessment.Application.Assignments;
using Assessment.Application.Common.Exceptions;
using Assessment.Application.Competencies;
using Assessment.Application.Cycles;
using Assessment.Application.Employees;
using Assessment.Application.Reports.Contracts;
using Assessment.Application.Templates;
using Assessment.Domain.Enums;

namespace Assessment.Application.Reports
{
    public class ReportService(
        ICycleRepository cycles,
        IAssignmentRepository assignmentRepository,
        IEmployeeRepository employees,
        ITemplateRepository templates,
        ICompetencyRepository competencies,
        IReportCalculator calculator)
    {
        public Task<List<MyReportItem>> GetMyAsync(int employeeId, CancellationToken ct = default) =>
            cycles.ListClosedForRevieweeAsync(employeeId, ct);

        public async Task<ReportResponse> GetAsync(
            int requesterId, bool requesterIsAdmin, int cycleId, int revieweeId, CancellationToken ct = default)
        {
            if (!requesterIsAdmin && requesterId != revieweeId)
                throw new ForbiddenException("You can only view your own report.");

            var assignments = await assignmentRepository.GetForRevieweeAsync(cycleId, revieweeId, ct);

            if (assignments.Count == 0)
                throw new NotFoundException($"Employee {revieweeId} was not a participant of cycle {cycleId}.");

            var cycle = await cycles.GetByIdAsync(cycleId, ct)
                ?? throw new InvalidOperationException($"Cycle {cycleId} was not found.");

            if (cycle.Status != CycleStatus.Closed)
                throw new ConflictException("The report is available only after the cycle is Closed.");

            var revieweeName = await employees.GetFullNameAsync(revieweeId, ct)
                ?? throw new InvalidOperationException($"Employee {revieweeId} was not found.");

            var questions = await templates.GetQuestionsAsync(cycle.TemplateId, ct);

            var competencyIds = questions.Where(q => q.CompetencyId is not null).Select(q => q.CompetencyId!.Value).Distinct().ToList();
            var competencyNames = await competencies.GetNamesAsync(competencyIds, ct);

            var answers = await assignmentRepository.GetAnswersAsync(assignments.Select(a => a.Id).ToList(), ct);

            var report = calculator.Calculate(new ReportInput(questions, competencyNames, assignments, answers));

            return new ReportResponse(
                cycle.Name, revieweeName, report.Competencies, report.TextAnswers, report.SelfTextAnswers);
        }
    }
}
