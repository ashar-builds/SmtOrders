using Microsoft.Extensions.Logging;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Components;

public sealed class GetComponentsHandler(IComponentsApi api, ILogger<GetComponentsHandler> logger) : IHandler
{
    public async Task<Result<IReadOnlyList<ComponentResponse>>> HandleAsync(CancellationToken cancellationToken) =>
        (await api.GetComponentsAsync(cancellationToken).ToResultAsync()).Logged(logger, "Loading the components");
}
