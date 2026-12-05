using Microsoft.Extensions.Logging;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Orders;

public sealed class UpdateOrderHandler(IOrdersApi api, ILogger<UpdateOrderHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(Guid id, UpdateOrderRequest request, CancellationToken cancellationToken) =>
        (await api.UpdateOrderAsync(id, request, cancellationToken).ToResultAsync()).Logged(logger, "Updating an order");
}
