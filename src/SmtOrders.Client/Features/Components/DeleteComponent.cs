using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Components;

public sealed class DeleteComponentHandler(IComponentsApi api, ILogger<DeleteComponentHandler> logger) : IHandler
{
    public async Task<Result<Unit>> HandleAsync(Guid id, CancellationToken cancellationToken) =>
        (await api.DeleteComponentAsync(id, cancellationToken).ToResultAsync(logger)).Logged(logger, "Deleting a component");
}
