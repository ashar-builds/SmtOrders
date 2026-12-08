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

        var order = await orders.FindAsync(id, cancellationToken);

        if (order is null)
        {
            logger.NotFound(Operation, id);
            return OrderErrors.NotFound(id);
        }

        var added = await boards.GetByIdsAsync(request.AddBoardIds.ToList(), cancellationToken);
        var missing = Selection.Missing(request.AddBoardIds, added);

        if (missing.Count > 0)
        {
            logger.MissingSelection(Operation, missing);
            return BoardErrors.NotFound(missing);
        }

        var total = await orders.CountBoardsAsync(id, cancellationToken);
        await orders.LoadBoardsAsync(order, [.. request.AddBoardIds, .. request.RemoveBoardIds], cancellationToken);
        var loaded = order.Boards.Count;
        order.ChangeBoards(added, request.RemoveBoardIds);

        if (total - loaded + order.Boards.Count == 0)
        {
            var empty = InputGuard.Invalid("An order needs at least one board.");
            logger.InvalidInput(Operation, empty.Reasons);
            return empty;
        }

        order.Description = request.Description;
        order.OrderDate = request.OrderDate;
        logger.Saving(Operation);
        await orders.SaveChangesAsync(cancellationToken);

        LogOrderUpdated(id, request.AddBoardIds.Count, request.RemoveBoardIds.Count);
        return new IdResponse(id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} was updated ({Added} boards to add, {Removed} to remove)")]
    private partial void LogOrderUpdated(Guid orderId, int added, int removed);
}
