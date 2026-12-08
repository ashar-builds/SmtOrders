using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Orders;

public sealed partial class GetOrdersHandler(IOrderRepository repository, ILogger<GetOrdersHandler> logger) : IHandler
{
    private const string Operation = "Listing the orders";

    public async Task<Result<PagedResponse<OrderResponse>>> HandleAsync(OrderQuery query, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Request(query) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var page = await repository.GetPageAsync(query, cancellationToken);

        LogOrdersReturned(page.Items.Count, page.TotalCount, page.Page);
        return page;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Returned {Count} of {TotalCount} orders (page {Page})")]
    private partial void LogOrdersReturned(int count, int totalCount, int page);
}
