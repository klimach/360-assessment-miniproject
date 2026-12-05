using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Assessment.Api.Features.Auth;

namespace Assessment.Api.Features.Assignments
{
    [ApiController]
    [Route("api")]
    [Authorize]
    public class AssignmentsController(AssignmentService service) : ControllerBase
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
    }
}
