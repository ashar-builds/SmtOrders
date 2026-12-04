using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Features.Orders;

public sealed partial class DeleteOrderHandler(IOrderRepository repository, ILogger<DeleteOrderHandler> logger) : IHandler
{
    public async Task<Result<Unit>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await repository.GetWithBoardsAsync(id, cancellationToken);

        if (order is null)
        {
            return OrderErrors.NotFound(id);
        }

        if (order.Boards.Count > 0)
        {
            LogDeleteBlocked(id, order.Boards.Count);
            return OrderErrors.HasBoards(order);
        }

        repository.Remove(order);
        await repository.SaveChangesAsync(cancellationToken);

        LogOrderDeleted(id);
        return Unit.Value;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} was deleted")]
    private partial void LogOrderDeleted(Guid orderId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Order {OrderId} was not deleted because it still has {BoardCount} boards")]
    private partial void LogDeleteBlocked(Guid orderId, int boardCount);
}
