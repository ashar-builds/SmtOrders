using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Orders;

public sealed class CreateOrderHandler(IOrdersApi api, ILogger<CreateOrderHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(CreateOrderRequest request, CancellationToken cancellationToken) =>
        (await api.CreateOrderAsync(request, cancellationToken).ToResultAsync(logger)).Logged(logger, "Creating an order");
}
