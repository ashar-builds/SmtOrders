using Serilog;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Health;
using SmtOrders.Api.Common.Logging;
using SmtOrders.Api.Common.Persistence;

Log.Logger = SerilogExtensions.CreateBootstrapLogger();

try
{
    Log.Information("Starting the SMT Orders API");

    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddSerilogLogging();
    builder.Services.AddPersistence(builder.Configuration);
    builder.Services.AddHandlers();
    builder.Services.AddApiServices();
    builder.Services.AddClientCors(builder.Configuration);
    builder.Services.AddHealth();
    builder.Services.AddApiAuthentication(builder.Configuration);
    builder.Services.AddRequestRateLimiting(builder.Configuration);

    var app = builder.Build();

    await app.ApplyDevelopmentMigrationsAsync();

    app.UseApiPipeline();

    app.Run();

    Log.Information("The SMT Orders API stopped");
}
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "The host terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
