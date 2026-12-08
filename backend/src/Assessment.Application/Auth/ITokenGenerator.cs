using Assessment.Domain.Entities;

namespace Assessment.Application.Auth
{
    public record AccessToken(string Value, DateTime ExpiresAt);

    public interface ITokenGenerator
    {
        AccessToken Generate(Employee employee);
    }
}
