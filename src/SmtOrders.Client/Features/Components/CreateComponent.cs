using Microsoft.Extensions.Logging;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Components;

public sealed class CreateComponentHandler(IComponentsApi api, ILogger<CreateComponentHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(CreateComponentRequest request, CancellationToken cancellationToken) =>
        (await api.CreateComponentAsync(request, cancellationToken).ToResultAsync()).Logged(logger, "Creating a component");
}
