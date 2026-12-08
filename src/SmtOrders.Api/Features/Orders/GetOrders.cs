using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Orders;

public sealed partial class GetOrdersHandler(IOrderRepository repository, ILogger<GetOrdersHandler> logger) : IHandler
{
    private const string Operation = "Listing the orders";

    public async Task<Result<IReadOnlyList<OrderResponse>>> HandleAsync(CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        var orders = await repository.GetAllWithBoardsAndComponentsAsync(cancellationToken);

        IReadOnlyList<OrderResponse> responses = orders.Select(order => order.ToResponse()).ToList();
        LogOrdersReturned(orders.Count);
        return responses;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Count} orders were returned")]
    private partial void LogOrdersReturned(int count);
}
