namespace Assessment.Api.Features.Assignments
{
    public static class AssignmentServiceCollectionExtensions
    {
        public static IServiceCollection AddAssignments(this IServiceCollection services)
        {
            services.AddScoped<AssignmentService>();
            services.AddScoped<SubmissionService>();
            return services;
        }
    }
}
