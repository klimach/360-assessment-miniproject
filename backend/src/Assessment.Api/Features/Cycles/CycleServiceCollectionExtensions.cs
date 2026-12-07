namespace Assessment.Api.Features.Cycles
{
    public static class CycleServiceCollectionExtensions
    {
        public static IServiceCollection AddCycles(this IServiceCollection services)
        {
            services.AddSingleton<IAssignmentMatrixGenerator, AssignmentMatrixGenerator>();
            services.AddScoped<CycleService>();
            return services;
        }
    }
}
