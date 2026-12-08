using Assessment.Api.Auth;
using Assessment.Application.Cycles;
using Assessment.Application.Cycles.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Assessment.Api.Controllers
{
    [ApiController]
    [Route("api/cycles")]
    [Authorize(Policy = Policies.Admin)]
    public class CyclesController(CycleService service) : ControllerBase
    {
        [HttpGet]
        [ProducesResponseType<List<CycleListItem>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<List<CycleListItem>>> GetAll(CancellationToken ct) =>
            Ok(await service.GetAllAsync(ct));

        [HttpGet("{id:int}")]
        [ProducesResponseType<CycleDetails>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CycleDetails>> Get(int id, CancellationToken ct) =>
            Ok(await service.GetAsync(id, ct));

        [HttpGet("{id:int}/assignments")]
        [ProducesResponseType<CycleAssignmentsResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CycleAssignmentsResponse>> GetAssignments(int id, CancellationToken ct) =>
            Ok(await service.GetAssignmentsAsync(id, ct));

        [HttpPost]
        [ProducesResponseType<CycleDetails>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<CycleDetails>> Create(CreateCycleRequest request, CancellationToken ct)
        {
            var created = await service.CreateAsync(request, ct);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        [HttpPost("{id:int}/start")]
        [ProducesResponseType<CycleDetails>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CycleDetails>> Start(int id, CancellationToken ct) =>
            Ok(await service.StartAsync(id, ct));

        [HttpPost("{id:int}/close")]
        [ProducesResponseType<CycleDetails>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CycleDetails>> Close(int id, CancellationToken ct) =>
            Ok(await service.CloseAsync(id, ct));
    }
}
