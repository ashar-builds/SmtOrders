using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Orders;

public sealed partial class CreateOrderHandler(
    IOrderRepository orders,
    IBoardRepository boards,
    ILogger<CreateOrderHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (InputGuard.Request(request) is { } invalid)
        {
            return invalid;
        }

        var selected = await boards.GetByIdsAsync(request.BoardIds.ToList(), cancellationToken);
        var missing = Selection.Missing(request.BoardIds, selected);

        if (missing.Count > 0)
        {
            return BoardErrors.NotFound(missing);
        }

        var order = new Order { Description = request.Description, OrderDate = request.OrderDate };
        order.ReplaceBoards(selected);

        orders.Add(order);
        await orders.SaveChangesAsync(cancellationToken);

        LogOrderCreated(order.Id, selected.Count);
        return new IdResponse(order.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} was created with {BoardCount} boards")]
    private partial void LogOrderCreated(Guid orderId, int boardCount);
}
