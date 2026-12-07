using System.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;

namespace Assessment.Api.Common.Errors
{
    public static class ProblemDetailsDefaults
    {
        private static readonly Dictionary<int, string> DefaultDetails = new()
        {
            [StatusCodes.Status400BadRequest] = "One or more validation errors occurred.",
            [StatusCodes.Status401Unauthorized] = "Authentication is required to access this resource.",
            [StatusCodes.Status403Forbidden] = "You do not have permission to access this resource.",
            [StatusCodes.Status404NotFound] = "The requested resource was not found.",
            [StatusCodes.Status405MethodNotAllowed] = "The HTTP method is not allowed for this resource.",
            [StatusCodes.Status409Conflict] = "The request conflicts with the current state of the resource.",
            [StatusCodes.Status429TooManyRequests] = "Too many requests. Please try again later.",
            [StatusCodes.Status500InternalServerError] = "An unexpected error occurred. Please try again later."
        };

        public static void Customize(ProblemDetailsContext context)
        {
            var problem = context.ProblemDetails;
            var status = problem.Status ?? context.HttpContext.Response.StatusCode;

            problem.Detail ??= DefaultDetails.GetValueOrDefault(status, ReasonPhrases.GetReasonPhrase(status));
            problem.Instance ??= context.HttpContext.Request.Path;
            problem.Extensions.TryAdd("traceId",
                Activity.Current?.Id ?? context.HttpContext.Features.Get<IHttpActivityFeature>()?.Activity.Id ?? context.HttpContext.TraceIdentifier);
        }
    }
}
