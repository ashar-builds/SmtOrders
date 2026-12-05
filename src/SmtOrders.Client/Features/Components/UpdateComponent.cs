using Microsoft.Extensions.Logging;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Components;

public sealed class UpdateComponentHandler(IComponentsApi api, ILogger<UpdateComponentHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(Guid id, UpdateComponentRequest request, CancellationToken cancellationToken) =>
        (await api.UpdateComponentAsync(id, request, cancellationToken).ToResultAsync()).Logged(logger, "Updating a component");
}
