using Assessment.Application.Assignments;
using Assessment.Application.Auth;
using Assessment.Application.Competencies;
using Assessment.Application.Cycles;
using Assessment.Application.Employees;
using Assessment.Application.Reports;
using Assessment.Application.Templates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Assessment.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<IAssignmentMatrixGenerator, AssignmentMatrixGenerator>();
            services.AddSingleton<IReportCalculator, ReportCalculator>();

            services.AddScoped<AuthService>();
            services.AddScoped<EmployeeManagerValidator>();
            services.AddScoped<EmployeeService>();
            services.AddScoped<CompetencyService>();
            services.AddScoped<TemplateService>();
            services.AddScoped<CycleService>();
            services.AddScoped<AssignmentService>();
            services.AddScoped<SubmissionService>();
            services.AddScoped<ReportService>();
            return services;
        }
    }
}
