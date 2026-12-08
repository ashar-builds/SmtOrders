using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using SmtOrders.Api.Common.Middleware;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Common.Api;

public static class ApiServiceCollectionExtensions
{
    private const string TextJsonMediaType = "text/json";

    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddControllers(RestrictToApplicationJson)
            .AddJsonOptions(options => ApiJson.Configure(options.JsonSerializerOptions));

        services.AddModelValidationLogging();
        services.ConfigureHttpJsonOptions(options => ApiJson.Configure(options.SerializerOptions));

        services.AddOpenApi();
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }

    private static void RestrictToApplicationJson(MvcOptions options)
    {
        options.OutputFormatters.RemoveType<StringOutputFormatter>();

        foreach (var formatter in options.OutputFormatters.OfType<SystemTextJsonOutputFormatter>())
        {
            formatter.SupportedMediaTypes.Remove(TextJsonMediaType);
        }

        foreach (var formatter in options.InputFormatters.OfType<SystemTextJsonInputFormatter>())
        {
            formatter.SupportedMediaTypes.Remove(TextJsonMediaType);
        }
    }
}
