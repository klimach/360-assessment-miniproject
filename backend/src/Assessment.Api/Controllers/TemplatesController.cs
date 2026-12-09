using Assessment.Api.Auth;
using Assessment.Application.Templates;
using Assessment.Application.Templates.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Assessment.Api.Controllers
{
    [ApiController]
    [Route("api/templates")]
    [Authorize(Policy = Policies.Admin)]
    public class TemplatesController(TemplateService service) : ControllerBase
    {
        [HttpGet]
        [ProducesResponseType<List<TemplateListItem>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<List<TemplateListItem>>> GetAll(CancellationToken ct) =>
            Ok(await service.GetAllAsync(ct));

        [HttpGet("{id:int}")]
        [ProducesResponseType<TemplateDetails>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TemplateDetails>> Get(int id, CancellationToken ct) =>
            Ok(await service.GetAsync(id, ct));

        [HttpPost]
        [ProducesResponseType<TemplateDetails>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<TemplateDetails>> Create(CreateTemplateRequest request, CancellationToken ct)
        {
            var created = await service.CreateAsync(request, ct);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        [HttpPost("{id:int}/questions")]
        [ProducesResponseType<QuestionResponse>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<QuestionResponse>> AddQuestion(
            int id, CreateQuestionRequest request, CancellationToken ct)
        {
            var created = await service.AddQuestionAsync(id, request, ct);
            return CreatedAtAction(nameof(Get), new { id }, created);
        }

        [HttpDelete("{id:int}/questions/{questionId:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> DeleteQuestion(int id, int questionId, CancellationToken ct)
        {
            await service.DeleteQuestionAsync(id, questionId, ct);
            return NoContent();
        }
    }
}
