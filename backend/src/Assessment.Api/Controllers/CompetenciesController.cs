using Assessment.Api.Auth;
using Assessment.Application.Competencies;
using Assessment.Application.Competencies.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Assessment.Api.Controllers
{
    [ApiController]
    [Route("api/competencies")]
    [Authorize(Policy = Policies.Admin)]
    public class CompetenciesController(CompetencyService service) : ControllerBase
    {
        [HttpGet]
        [ProducesResponseType<List<CompetencyResponse>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<List<CompetencyResponse>>> GetAll(CancellationToken ct) =>
            Ok(await service.GetAllAsync(ct));

        [HttpPost]
        [ProducesResponseType<CompetencyResponse>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CompetencyResponse>> Create(CreateCompetencyRequest request, CancellationToken ct)
        {
            var created = await service.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetAll), null, created);
        }
    }
}
