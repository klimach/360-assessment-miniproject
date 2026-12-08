using Assessment.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Assessment.Api.Errors
{
    public sealed class AppExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<AppExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            var problem = exception switch
            {
                ValidationException e => new ValidationProblemDetails(e.Errors.ToDictionary()) { Status = StatusCodes.Status400BadRequest, Detail = e.Message },
                ForbiddenException e => new ProblemDetails { Status = StatusCodes.Status403Forbidden, Detail = e.Message },
                NotFoundException e => new ProblemDetails { Status = StatusCodes.Status404NotFound, Detail = e.Message },
                ConflictException e => new ProblemDetails { Status = StatusCodes.Status409Conflict, Detail = e.Message },
                _ => new ProblemDetails { Status = StatusCodes.Status500InternalServerError }
            };

            if (problem.Status == StatusCodes.Status500InternalServerError)
            {
                logger.LogError(exception, "Unhandled exception while processing {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
            }

            httpContext.Response.StatusCode = problem.Status!.Value;
            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem
            });
        }
    }
}
