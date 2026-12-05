using Microsoft.AspNetCore.Components;

namespace SmtOrders.Client.Common.Components;

public abstract class CancellableComponentBase : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource cancellation = new();

    protected CancellationToken CancellationToken => cancellation.Token;

    public void Dispose()
    {
        cancellation.Cancel();
        cancellation.Dispose();
        GC.SuppressFinalize(this);
    }
}
