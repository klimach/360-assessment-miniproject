namespace Assessment.Api.Common.Errors
{
    public class ForbiddenException(string message) : Exception(message);
}
