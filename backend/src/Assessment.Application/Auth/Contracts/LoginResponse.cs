namespace Assessment.Application.Auth.Contracts
{
    public record LoginResponse(string Token, DateTime ExpiresAt, string Role, string FullName);
}
