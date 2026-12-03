namespace Assessment.Api.Features.Employees
{
    public static class EmployeeServiceCollectionExtensions
    {
        public static IServiceCollection AddEmployees(this IServiceCollection services)
        {
            services.AddScoped<EmployeeManagerValidator>();
            services.AddScoped<EmployeeService>();
            return services;
        }
    }
}
