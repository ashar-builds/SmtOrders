using System.Numerics;
using BlazorBlueprint.Components;
using BlazorBlueprint.Primitives;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace SmtOrders.Client.Tests.Support;

public abstract class ClientComponentTests : BunitContext
{
    protected ClientComponentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddClientUnderTest(Server, Clock);
        Services.AddBlazorBlueprintComponents();
        Hosts = Render<BbPortalHost>();
        Toasts = Render<BbToastProvider>();
    }

    internal FakeApiServer Server { get; } = new();

    protected FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 4, 9, 30, 45, TimeSpan.Zero));

    protected IRenderedComponent<BbPortalHost> Hosts { get; }

    protected IRenderedComponent<BbToastProvider> Toasts { get; }

    protected Task SetTextAsync(string label, string value) =>
        Hosts.InvokeAsync(() => Hosts.FindComponents<BbFormFieldInput<string>>().Single(field => field.Instance.Label == label).Instance.ValueChanged.InvokeAsync(value));

    protected Task SetNumberAsync<TNumber>(string label, TNumber value)
        where TNumber : struct, INumber<TNumber> =>
        Hosts.InvokeAsync(() => Hosts.FindComponents<BbFormFieldNumericInput<TNumber>>().Single(field => field.Instance.Label == label).Instance.ValueChanged.InvokeAsync(value));

    protected Task SetSelectionAsync(string label, params Guid[] ids) =>
        Hosts.InvokeAsync(() => Hosts.FindComponents<BbFormFieldMultiSelect<Guid>>().Single(field => field.Instance.Label == label).Instance.ValuesChanged.InvokeAsync(ids));

    protected Task SetDateAsync(string label, DateTime? value) =>
        Hosts.InvokeAsync(() => Hosts.FindComponents<BbFormFieldDateTimePicker>().Single(field => field.Instance.Label == label).Instance.ValueChanged.InvokeAsync(value));

    [TestCleanup]
    public void DisposeServer() => Server.Dispose();
}
