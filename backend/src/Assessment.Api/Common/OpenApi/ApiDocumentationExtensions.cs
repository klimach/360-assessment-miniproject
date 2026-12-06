using Microsoft.OpenApi;

namespace Assessment.Api.Common.OpenApi
{
    public static class ApiDocumentationExtensions
    {
        private const string BearerScheme = "Bearer";

        public static IServiceCollection AddApiDocumentation(this IServiceCollection services) =>
            services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition(BearerScheme, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT"
                });
                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(BearerScheme, document)] = []
                });
            });

        public static WebApplication UseApiDocumentation(this WebApplication app)
        {
            if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            return app;
        }
    }
}
