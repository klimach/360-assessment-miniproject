namespace Assessment.Api.Features.Templates
{
    public static class TemplateServiceCollectionExtensions
    {
        public static IServiceCollection AddTemplates(this IServiceCollection services)
        {
            services.AddScoped<TemplateService>();
            return services;
        }
    }
}
