using Microsoft.AspNetCore.Components;

namespace SmtOrders.Client.Common.Layout;

public partial class MainLayout
{
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await Theme.InitializeAsync();
        }
    }
}
