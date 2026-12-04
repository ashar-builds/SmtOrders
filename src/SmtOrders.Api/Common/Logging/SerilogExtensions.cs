using System.Globalization;
using Serilog;

namespace SmtOrders.Api.Common.Logging;

public static class SerilogExtensions
{
    public static Serilog.ILogger CreateBootstrapLogger() =>
        new LoggerConfiguration()
            .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
            .CreateBootstrapLogger();

    public static IServiceCollection AddSerilogLogging(this IServiceCollection services) =>
        services.AddSerilog((serviceProvider, configuration) => configuration
            .ReadFrom.Configuration(serviceProvider.GetRequiredService<IConfiguration>())
            .ReadFrom.Services(serviceProvider)
            .Enrich.FromLogContext());
}
