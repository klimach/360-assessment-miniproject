using Assessment.Api.Auth;
using Assessment.Application.Assignments;
using Assessment.Application.Assignments.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Assessment.Api.Controllers
{
    [ApiController]
    [Route("api")]
    [Authorize]
    public class AssignmentsController(AssignmentService service, SubmissionService submissionService) : ControllerBase
    {
        [HttpGet("my/assignments")]
        [ProducesResponseType<List<MyAssignmentItem>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<List<MyAssignmentItem>>> GetMy(CancellationToken ct) =>
            Ok(await service.GetMyAsync(User.GetEmployeeId(), ct));

        [HttpGet("assignments/{id:int}")]
        [ProducesResponseType<Questionnaire>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<Questionnaire>> GetQuestionnaire(int id, CancellationToken ct) =>
            Ok(await service.GetQuestionnaireAsync(User.GetEmployeeId(), id, ct));

        [HttpPost("assignments/{id:int}/submit")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Submit(int id, SubmitAnswersRequest request, CancellationToken ct)
        {
            await submissionService.SubmitAsync(User.GetEmployeeId(), id, request, ct);
            return NoContent();
        }
    }
}
