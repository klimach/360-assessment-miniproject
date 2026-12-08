using Assessment.Application.Assignments.Contracts;
using Assessment.Application.Common.Exceptions;
using Assessment.Application.Common.Persistence;
using Assessment.Application.Cycles;
using Assessment.Application.Templates;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;

namespace Assessment.Application.Assignments
{
    public class SubmissionService(
        IAssignmentRepository assignments,
        ICycleRepository cycles,
        ITemplateRepository templates,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        public const int MaxTextLength = 1000;

        public async Task SubmitAsync(
            int employeeId, int assignmentId, SubmitAnswersRequest request, CancellationToken ct = default)
        {
            var assignment = await assignments.GetByIdAsync(assignmentId, ct)
                ?? throw new NotFoundException($"Assignment {assignmentId} was not found.");

            if (assignment.ReviewerId != employeeId)
                throw new ForbiddenException("You do not have access to this assignment.");

            var cycle = await cycles.GetByIdAsync(assignment.CycleId, ct)
                ?? throw new InvalidOperationException($"Cycle {assignment.CycleId} was not found.");

            if (cycle.Status != CycleStatus.Active)
                throw new ConflictException("The cycle is not Active, so answers are no longer accepted.");

            if (assignment.SubmittedAt is not null)
                throw new ConflictException("This questionnaire has already been submitted.");

            var questionTypes = (await templates.GetQuestionsAsync(cycle.TemplateId, ct))
                .ToDictionary(q => q.Id, q => q.Type);

            var answers = BuildAnswers(assignment.Id, questionTypes, request.Answers ?? []);

            assignments.AddAnswers(answers);
            assignment.SubmittedAt = timeProvider.GetUtcNow().UtcDateTime;

            try
            {
                await unitOfWork.SaveChangesAsync(ct);
            }
            catch (UniqueConstraintViolationException)
            {
                throw new ConflictException("This questionnaire has already been submitted.");
            }
        }

        private static List<Answer> BuildAnswers(
            int assignmentId,
            IReadOnlyDictionary<int, QuestionType> questionTypes,
            IReadOnlyList<AnswerRequest?> items)
        {
            var errors = new Dictionary<string, List<string>>();
            var answered = new HashSet<int>();
            var result = new List<Answer>();

            void AddError(string key, string message)
            {
                if (!errors.TryGetValue(key, out var list))
                    errors[key] = list = [];
                list.Add(message);
            }

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var prefix = $"answers[{i}]";

                if (item is null)
                {
                    AddError(prefix, "Answer must not be null.");
                    continue;
                }

                if (!questionTypes.TryGetValue(item.QuestionId, out var type))
                {
                    AddError($"{prefix}.questionId",
                        $"Question {item.QuestionId} does not belong to this questionnaire.");
                    continue;
                }

                if (!answered.Add(item.QuestionId))
                {
                    AddError($"{prefix}.questionId",
                        $"Question {item.QuestionId} is answered more than once.");
                    continue;
                }

                if (type == QuestionType.Rating)
                {
                    if (item.Text is not null)
                        AddError($"{prefix}.text", "Text must not be provided for a Rating question.");

                    if (item.Rating is not { } rating)
                        AddError($"{prefix}.rating", "Rating is required for a Rating question.");
                    else if (rating != Math.Truncate(rating) || rating < 1 || rating > 5)
                        AddError($"{prefix}.rating", "Rating must be an integer from 1 to 5.");
                    else
                        result.Add(new Answer
                        {
                            AssignmentId = assignmentId,
                            QuestionId = item.QuestionId,
                            Rating = (int)rating
                        });
                }
                else
                {
                    if (item.Rating is not null)
                        AddError($"{prefix}.rating", "Rating must not be provided for a Text question.");

                    var text = item.Text?.Trim();
                    if (string.IsNullOrEmpty(text))
                        AddError($"{prefix}.text", "Text is required for a Text question.");
                    else if (text.Length > MaxTextLength)
                        AddError($"{prefix}.text", $"Text must not exceed {MaxTextLength} characters.");
                    else
                        result.Add(new Answer
                        {
                            AssignmentId = assignmentId,
                            QuestionId = item.QuestionId,
                            Text = text
                        });
                }
            }

            foreach (var questionId in questionTypes.Keys.Where(id => !answered.Contains(id)).OrderBy(id => id))
                AddError("answers", $"There is no answer for question {questionId}.");

            if (errors.Count > 0)
                throw new ValidationException(
                    errors.ToDictionary(e => e.Key, e => e.Value.ToArray()),
                    "One or more validation errors occurred.");

            return result;
        }
    }
}
