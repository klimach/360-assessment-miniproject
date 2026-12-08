using System.ComponentModel.DataAnnotations;
using Assessment.Application.Common.Exceptions;
using Assessment.Application.Auth;
using Assessment.Application.Auth.Contracts;
using Assessment.Api.Auth;
using Assessment.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ValidationException = Assessment.Application.Common.Exceptions.ValidationException;

namespace Assessment.IntegrationTests.TestEndpoints
{
    [ApiController]
    [Route("test")]
    public class TestEndpointsController : ControllerBase
    {
        public const string UnhandledMessage = "Sensitive internal failure details";

        [HttpGet("authenticated")]
        public IActionResult Authenticated() => NoContent();

        [HttpGet("admin")]
        [Authorize(Policy = Policies.Admin)]
        public IActionResult AdminOnly() => NoContent();

        [HttpGet("employee")]
        [Authorize(Policy = Policies.Employee)]
        public IActionResult EmployeeOnly() => NoContent();

        [HttpGet("throw/{kind}")]
        [AllowAnonymous]
        public IActionResult Throw(string kind) => throw kind switch
        {
            "validation" => new ValidationException("FullName", "Full name is too long."),
            "forbidden" => new ForbiddenException("You cannot edit this assignment."),
            "not-found" => new NotFoundException("Cycle 42 was not found."),
            "conflict" => new ConflictException("Cycle is already closed."),
            _ => new InvalidOperationException(UnhandledMessage)
        };

        [HttpPost("validate")]
        [AllowAnonymous]
        public IActionResult Validate(ValidatedRequest request) => NoContent();

        public record ValidatedRequest([Required] string Name, [Range(1, 5)] int Score);
    }
}
