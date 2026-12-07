using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace SmtOrders.Client.Common.Layout;

public sealed partial class MainLayout : IDisposable
{
    private bool drawerOpen;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    protected override void OnInitialized() => Navigation.LocationChanged += CloseDrawer;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await Theme.InitializeAsync();
        }
    }

    public void Dispose() => Navigation.LocationChanged -= CloseDrawer;

    private void CloseDrawer(object? sender, LocationChangedEventArgs args)
    {
        drawerOpen = false;
        StateHasChanged();
    }
}
