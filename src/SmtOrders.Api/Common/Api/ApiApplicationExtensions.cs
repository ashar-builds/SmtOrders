using Scalar.AspNetCore;
using Serilog;
using SmtOrders.Api.Common.Health;
using SmtOrders.Api.Common.Logging;

namespace SmtOrders.Api.Common.Api;

public static class ApiApplicationExtensions
{
    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseMiddleware<RequestIdMiddleware>();
        app.UseSerilogRequestLogging(options => options.GetLevel = RequestLogLevel.For);
        app.UseMiddleware<CorsRejectionLogging>();
        app.UseCors(CorsServiceCollectionExtensions.PolicyName);
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseAuthorization();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        app.MapControllers().RequireAuthorization(AuthenticationServiceCollectionExtensions.AccessPolicy);
        app.MapHealth();

        return app;
    }
}
