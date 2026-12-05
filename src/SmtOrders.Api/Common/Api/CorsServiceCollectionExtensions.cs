using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using SmtOrders.Api.Common.Options;

namespace SmtOrders.Api.Common.Api;

public static class CorsServiceCollectionExtensions
{
    public const string PolicyName = "ClientApp";

    public static IServiceCollection AddClientCors(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AllowedOriginsOptions>()
            .Bind(configuration.GetSection(AllowedOriginsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<AllowedOriginsOptions>, AllowedOriginsValidator>();
        services.AddCors();
        services.AddTransient<IConfigureOptions<CorsOptions>, ClientCorsPolicySetup>();

        return services;
    }
}
