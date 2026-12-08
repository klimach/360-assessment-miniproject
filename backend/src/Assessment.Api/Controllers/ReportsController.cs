using Assessment.Api.Auth;
using Assessment.Application.Reports;
using Assessment.Application.Reports.Contracts;
using Assessment.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Assessment.Api.Controllers
{
    [ApiController]
    [Route("api")]
    [Authorize]
    public class ReportsController(ReportService service) : ControllerBase
    {
        [HttpGet("cycles/{id:int}/reports/{employeeId:int}")]
        [Authorize(Policy = Policies.Admin)]
        [ProducesResponseType<ReportResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ReportResponse>> Get(int id, int employeeId, CancellationToken ct) =>
            Ok(await service.GetAsync(User.GetEmployeeId(), User.IsInRole(Roles.Admin), id, employeeId, ct));

        [HttpGet("my/reports")]
        [ProducesResponseType<List<MyReportItem>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<List<MyReportItem>>> GetMy(CancellationToken ct) =>
            Ok(await service.GetMyAsync(User.GetEmployeeId(), ct));

        [HttpGet("my/reports/{cycleId:int}")]
        [ProducesResponseType<ReportResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ReportResponse>> GetMyReport(int cycleId, CancellationToken ct)
        {
            var employeeId = User.GetEmployeeId();
            return Ok(await service.GetAsync(employeeId, User.IsInRole(Roles.Admin), cycleId, employeeId, ct));
        }
    }
}
