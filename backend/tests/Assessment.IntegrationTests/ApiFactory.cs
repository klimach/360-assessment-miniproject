using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Assessment.IntegrationTests
{
    public sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
    {
        public const string AdminPassword = "admin-password";
        public const string EmployeePassword = "employee-password";
        public const int LoginPermitLimit = 10;
        public const string JwtKey = "integration-tests-signing-key-0123456789";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:Default", connectionString);
            builder.UseSetting("Seed:AdminPassword", AdminPassword);
            builder.UseSetting("Seed:EmployeePassword", EmployeePassword);
            builder.UseSetting("Jwt:Key", JwtKey);
            builder.UseSetting("LoginRateLimit:PermitLimit", LoginPermitLimit.ToString());
        }
    }
}
