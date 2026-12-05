using Microsoft.Extensions.DependencyInjection;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Client.Features.Boards;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Features.Orders;
using SmtOrders.Client.Tests.Support;

namespace SmtOrders.Client.Tests.Common;

[TestClass]
public sealed class HandlerRegistrationTests
{
    private static readonly Type[] ExpectedHandlers =
    [
        typeof(GetComponentsHandler), typeof(CreateComponentHandler), typeof(UpdateComponentHandler), typeof(DeleteComponentHandler),
        typeof(GetBoardsHandler), typeof(CreateBoardHandler), typeof(UpdateBoardHandler), typeof(DeleteBoardHandler),
        typeof(GetOrdersHandler), typeof(CreateOrderHandler), typeof(UpdateOrderHandler), typeof(DeleteOrderHandler),
    ];

    [TestMethod]
    public void AddHandlers_RegistersEveryHandlerAsScoped()
    {
        var services = new ServiceCollection().AddHandlers();

        foreach (var handler in ExpectedHandlers)
        {
            var descriptor = Assert.ContainsSingle(services.Where(candidate => candidate.ServiceType == handler));
            Assert.AreEqual(ServiceLifetime.Scoped, descriptor.Lifetime);
        }
    }

    [TestMethod]
    public void AddHandlers_RegistersNothingThatIsNotAHandler()
    {
        var services = new ServiceCollection().AddHandlers();

        Assert.HasCount(ExpectedHandlers.Length, services);
    }

    [TestMethod]
    public void AddHandlers_HandlersAreResolvableWithTheClientServices()
    {
        using var server = new FakeApiServer();
        using var provider = new ServiceCollection().AddClientUnderTest(server).BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        foreach (var handler in ExpectedHandlers)
        {
            Assert.IsNotNull(scope.ServiceProvider.GetRequiredService(handler));
        }
    }

    [TestMethod]
    public void AddHandlers_ScansTheGivenAssembly()
    {
        var services = new ServiceCollection().AddHandlers(typeof(GetOrdersHandler).Assembly);

        Assert.HasCount(ExpectedHandlers.Length, services);
    }
}
