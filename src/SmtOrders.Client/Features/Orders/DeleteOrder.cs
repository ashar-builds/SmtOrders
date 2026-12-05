using Microsoft.Extensions.Logging;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Orders;

public sealed class DeleteOrderHandler(IOrdersApi api, ILogger<DeleteOrderHandler> logger) : IHandler
{
    public async Task<Result<Unit>> HandleAsync(Guid id, CancellationToken cancellationToken) =>
        (await api.DeleteOrderAsync(id, cancellationToken).ToResultAsync()).Logged(logger, "Deleting an order");
}
