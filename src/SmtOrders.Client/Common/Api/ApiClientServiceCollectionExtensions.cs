using System.Text.Json;
using Microsoft.Extensions.Options;
using Refit;
using SmtOrders.Client.Common.Auth;
using SmtOrders.Client.Common.Options;
using SmtOrders.Client.Features.Boards;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Features.Orders;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Client.Common.Api;

public static class ApiClientServiceCollectionExtensions
{
    public static IServiceCollection AddApiOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ApiOptions>()
            .Bind(configuration.GetSection(ApiOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddApiClients(this IServiceCollection services)
    {
        var settings = new RefitSettings(new SystemTextJsonContentSerializer(CreateJsonOptions()));

        services.AddTransient<RequestTracingHandler>();
        services.AddTransient<ApiTokenHandler>();
        services.AddApiClient<IComponentsApi>(settings);
        services.AddApiClient<IBoardsApi>(settings);
        services.AddApiClient<IOrdersApi>(settings);

        return services;
    }

    internal static JsonSerializerOptions CreateJsonOptions()
    {
        var options = ApiJson.Configure(new JsonSerializerOptions());
        options.TypeInfoResolver = ClientJsonContext.Default;
        return options;
    }

    private static void AddApiClient<TApi>(this IServiceCollection services, RefitSettings settings)
        where TApi : class =>
        services.AddRefitGeneratedClient<TApi>(settings)
            .RemoveAllLoggers()
            .AddHttpMessageHandler<RequestTracingHandler>()
            .AddHttpMessageHandler<ApiTokenHandler>()
            .ConfigureHttpClient((provider, client) =>
                client.BaseAddress = new Uri(provider.GetRequiredService<IOptions<ApiOptions>>().Value.BaseAddress));
}
