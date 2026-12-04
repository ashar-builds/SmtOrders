using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmtOrders.Api.Common.Options;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Features.Orders;

namespace SmtOrders.Api.Common.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContext<AppDbContext>((provider, builder) =>
            builder.UseSqlServer(provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));

        services.AddScoped<IDatabaseMigrator, DatabaseMigrator>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IBoardRepository, BoardRepository>();
        services.AddScoped<IComponentRepository, ComponentRepository>();

        return services;
    }
}
