namespace Assessment.Api.Features.Competencies
{
    public static class CompetencyServiceCollectionExtensions
    {
        public static IServiceCollection AddCompetencies(this IServiceCollection services)
        {
            services.AddScoped<CompetencyService>();
            return services;
        }
    }
}
