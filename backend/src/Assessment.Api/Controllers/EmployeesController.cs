using Assessment.Api.Auth;
using Assessment.Application.Employees;
using Assessment.Application.Employees.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Assessment.Api.Controllers
{
    [ApiController]
    [Route("api/employees")]
    [Authorize(Policy = Policies.Admin)]
    public class EmployeesController(EmployeeService service) : ControllerBase
    {
        [HttpGet]
        [ProducesResponseType<List<EmployeeResponse>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<List<EmployeeResponse>>> GetAll(CancellationToken ct) =>
            Ok(await service.GetAllAsync(ct));

        [HttpGet("{id:int}")]
        [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<EmployeeResponse>> Get(int id, CancellationToken ct) =>
            Ok(await service.GetAsync(id, ct));

        [HttpPost]
        [ProducesResponseType<EmployeeResponse>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<EmployeeResponse>> Create(CreateEmployeeRequest request, CancellationToken ct)
        {
            var created = await service.CreateAsync(request, ct);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<EmployeeResponse>> Update(int id, UpdateEmployeeRequest request, CancellationToken ct) =>
            Ok(await service.UpdateAsync(id, request, ct));
    }
}