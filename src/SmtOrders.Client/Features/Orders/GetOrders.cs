using Microsoft.Extensions.Logging;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Orders;

public sealed class GetOrdersHandler(IOrdersApi api, ILogger<GetOrdersHandler> logger) : IHandler
{
    public async Task<Result<IReadOnlyList<OrderResponse>>> HandleAsync(CancellationToken cancellationToken) =>
        (await api.GetOrdersAsync(cancellationToken).ToResultAsync()).Logged(logger, "Loading the orders");
}
