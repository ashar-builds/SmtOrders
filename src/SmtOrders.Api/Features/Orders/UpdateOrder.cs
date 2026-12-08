using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Orders;

public sealed partial class UpdateOrderHandler(
    IOrderRepository orders,
    IBoardRepository boards,
    ILogger<UpdateOrderHandler> logger) : IHandler
{
    private const string Operation = "Updating an order";

    public async Task<Result<IdResponse>> HandleAsync(Guid id, UpdateOrderRequest request, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Combine(InputGuard.Id(id, nameof(id)), InputGuard.Request(request)) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var order = await orders.GetWithBoardsAsync(id, cancellationToken);

        if (order is null)
        {
            logger.NotFound(Operation, id);
            return OrderErrors.NotFound(id);
        }

        var selected = await boards.GetByIdsAsync(request.BoardIds.ToList(), cancellationToken);
        var missing = Selection.Missing(request.BoardIds, selected);

        if (missing.Count > 0)
        {
            logger.MissingSelection(Operation, missing);
            return BoardErrors.NotFound(missing);
        }

        order.Description = request.Description;
        order.OrderDate = request.OrderDate;
        order.ReplaceBoards(selected);
        logger.Saving(Operation);
        await orders.SaveChangesAsync(cancellationToken);

        LogOrderUpdated(order.Id, selected.Count);
        return new IdResponse(order.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} was updated and now includes {BoardCount} boards")]
    private partial void LogOrderUpdated(Guid orderId, int boardCount);
}
