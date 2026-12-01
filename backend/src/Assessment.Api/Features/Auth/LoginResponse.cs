namespace Assessment.Api.Features.Auth
{
    public record LoginResponse(string Token, DateTime ExpiresAt, string Role, string FullName);
}
