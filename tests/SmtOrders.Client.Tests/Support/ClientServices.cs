using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;

namespace SmtOrders.Client.Tests.Support;

internal static class ClientServices
{
    public const string BaseAddress = "http://api.test";

    public static IServiceCollection AddClientUnderTest(this IServiceCollection services, FakeApiServer server, TimeProvider? clock = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = BaseAddress })
            .Build();

        services.AddFakeLogging();
        services.AddSingleton(clock ?? TimeProvider.System);
        services.AddApiOptions(configuration);
        services.AddApiClients();
        services.AddSingleton<IAccessTokenProvider>(new FakeTokenProvider());
        services.AddHandlers();
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = server));

        return services;
    }
}
