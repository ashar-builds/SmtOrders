using System.Numerics;
using BlazorBlueprint.Components;
using BlazorBlueprint.Primitives;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Time.Testing;
using SmtOrders.Client.Common.Components;

namespace SmtOrders.Client.Tests.Support;

public abstract class ClientComponentTests : BunitContext
{
    protected ClientComponentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddClientUnderTest(Server, Clock);
        Services.AddBlazorBlueprintComponents();
        Authorization = this.AddAuthorization();
        Authorization.SetAuthorized("Test user");
        Hosts = Render<BbPortalHost>();
        Toasts = Render<BbToastProvider>();
    }

    internal FakeApiServer Server { get; } = new();

    protected BunitAuthorizationContext Authorization { get; }

    protected FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 4, 9, 30, 45, TimeSpan.Zero));

    protected IRenderedComponent<BbPortalHost> Hosts { get; }

    protected IRenderedComponent<BbToastProvider> Toasts { get; }

    protected Task SetTextAsync(string label, string value) =>
        Hosts.InvokeAsync(() => Field<BbFormFieldInput<string>>(field => field.Label, label).FindComponent<BbInputField<string>>().Instance.JsOnInput(value));

    protected Task SetNumberAsync<TNumber>(string label, TNumber value)
        where TNumber : struct, INumber<TNumber> =>
        Hosts.InvokeAsync(() => NumberField<TNumber>(label).Instance.ValueChanged.InvokeAsync(value));

    protected void TypeIntoNumber<TNumber>(string label, string text)
        where TNumber : struct, INumber<TNumber> =>
        Field<RequiredNumberField<TNumber>>(field => field.Label, label).Find("input").Input(text);

    protected Task SetSelectionAsync(string label, params Guid[] ids) =>
        Hosts.InvokeAsync(() => Field<BbFormFieldMultiSelect<Guid>>(field => field.Label, label).Instance.ValuesChanged.InvokeAsync(ids));

    protected Task SetDateAsync(string label, DateTime? value) =>
        Hosts.InvokeAsync(() => Field<BbFormFieldDateTimePicker>(field => field.Label, label).Instance.ValueChanged.InvokeAsync(value));

    private IRenderedComponent<BbFormFieldNumericInput<TNumber>> NumberField<TNumber>(string label)
        where TNumber : struct, INumber<TNumber> =>
        Field<BbFormFieldNumericInput<TNumber>>(field => field.Label, label);

    private IRenderedComponent<TField> Field<TField>(Func<TField, string?> labelOf, string label)
        where TField : IComponent =>
        Hosts.FindComponents<TField>().Single(field => labelOf(field.Instance) == $"{label} *");

    protected void OpenPicker() => Hosts.FindComponent<EntityPicker>().Find("div").FocusIn();

    [TestCleanup]
    public void DisposeServer() => Server.Dispose();
}
