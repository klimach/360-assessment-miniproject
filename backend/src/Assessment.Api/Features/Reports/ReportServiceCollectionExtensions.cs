namespace Assessment.Api.Features.Reports
{
    public static class ReportServiceCollectionExtensions
    {
        public static IServiceCollection AddReports(this IServiceCollection services)
        {
            services.AddSingleton<IReportCalculator, ReportCalculator>();
            services.AddScoped<ReportService>();
            return services;
        }
    }
}
