using Microsoft.Extensions.DependencyInjection;
using SmtOrders.Api.Common.Handlers;

namespace SmtOrders.Api.Tests.Common.Handlers;

[TestClass]
public sealed class HandlerRegistrationTests
{
    [TestMethod]
    public void AddHandlers_RegistersConcreteHandlersAsScoped()
    {
        var services = new ServiceCollection();

        services.AddHandlers(typeof(HandlerRegistrationTests).Assembly);

        var descriptor = Assert.ContainsSingle(services.Where(service => service.ServiceType == typeof(SampleHandler)));
        Assert.AreEqual(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    [TestMethod]
    public void AddHandlers_IgnoresAbstractHandlersAndUnrelatedTypes()
    {
        var services = new ServiceCollection();

        services.AddHandlers(typeof(HandlerRegistrationTests).Assembly);

        Assert.IsEmpty(services.Where(service => service.ServiceType == typeof(AbstractSampleHandler)));
        Assert.IsEmpty(services.Where(service => service.ServiceType == typeof(UnrelatedService)));
    }

    [TestMethod]
    public void AddHandlers_ResolvesHandlerWithItsDependencies()
    {
        var services = new ServiceCollection();
        services.AddSingleton<UnrelatedService>();
        services.AddHandlers(typeof(HandlerRegistrationTests).Assembly);
        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider.GetRequiredService<SampleHandler>();

        Assert.IsNotNull(handler.Dependency);
    }

    internal sealed class SampleHandler(UnrelatedService dependency) : IHandler
    {
        public UnrelatedService Dependency { get; } = dependency;
    }

    internal abstract class AbstractSampleHandler : IHandler;

    internal sealed class UnrelatedService;
}
