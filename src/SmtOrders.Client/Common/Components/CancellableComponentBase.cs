using Microsoft.AspNetCore.Components;

namespace SmtOrders.Client.Common.Components;

public abstract class CancellableComponentBase : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource cancellation = new();
    private ILogger? logger;

    [Inject]
    private ILoggerFactory Loggers { get; set; } = default!;

    protected ILogger Logger => logger ??= Loggers.CreateLogger(GetType());

    protected CancellationToken CancellationToken => cancellation.Token;

    public void Dispose()
    {
        cancellation.Cancel();
        cancellation.Dispose();
        GC.SuppressFinalize(this);
    }
}
