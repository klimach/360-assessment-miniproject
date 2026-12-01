namespace Assessment.Api.Common.Errors
{
    public static class ErrorHandlingExtensions
    {
        public static IServiceCollection AddErrorHandling(this IServiceCollection services)
        {
            services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsDefaults.Customize);
            services.AddExceptionHandler<AppExceptionHandler>();
            return services;
        }

        public static WebApplication UseErrorHandling(this WebApplication app)
        {
            app.UseExceptionHandler();
            app.UseStatusCodePages();
            return app;
        }
    }
}
