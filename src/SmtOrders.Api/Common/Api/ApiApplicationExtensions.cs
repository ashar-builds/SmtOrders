using Scalar.AspNetCore;
using Serilog;

namespace SmtOrders.Api.Common.Api;

public static class ApiApplicationExtensions
{
    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseSerilogRequestLogging();
        app.UseCors(CorsServiceCollectionExtensions.PolicyName);
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        app.MapControllers();

        return app;
    }
}
