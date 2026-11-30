namespace Assessment.Api.Common.Errors
{
    public class NotFoundException(string message) : Exception(message);
}
