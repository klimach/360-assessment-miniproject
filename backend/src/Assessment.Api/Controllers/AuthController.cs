using Assessment.Api.Auth;
using Assessment.Application.Auth;
using Assessment.Application.Auth.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Assessment.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController(AuthService authService) : ControllerBase
    {
        public const string InvalidCredentialsMessage = "Invalid email or password.";

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting(LoginRateLimiting.PolicyName)]
        [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
        {
            var response = await authService.LoginAsync(request, ct);
            return response is null
                ? Problem(detail: InvalidCredentialsMessage, statusCode: StatusCodes.Status401Unauthorized)
                : Ok(response);
        }
    }
}
