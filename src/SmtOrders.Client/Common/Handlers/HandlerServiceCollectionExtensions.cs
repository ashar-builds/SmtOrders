using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace SmtOrders.Client.Common.Handlers;

public static class HandlerServiceCollectionExtensions
{
    public static IServiceCollection AddHandlers(this IServiceCollection services) =>
        services.AddHandlers(typeof(IHandler).Assembly);

    public static IServiceCollection AddHandlers(this IServiceCollection services, Assembly assembly)
    {
        var handlerTypes = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IHandler)));

        foreach (var handlerType in handlerTypes)
        {
            services.AddScoped(handlerType);
        }

        return services;
    }
}
