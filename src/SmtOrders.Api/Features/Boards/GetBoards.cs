using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Boards;

public sealed partial class GetBoardsHandler(IBoardRepository repository, ILogger<GetBoardsHandler> logger) : IHandler
{
    private const string Operation = "Listing the boards";

    public async Task<Result<PagedResponse<BoardResponse>>> HandleAsync(BoardQuery query, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Request(query) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var page = await repository.GetPageAsync(query, cancellationToken);

        LogBoardsReturned(page.Items.Count, page.TotalCount, page.Page);
        return page;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Returned {Count} of {TotalCount} boards (page {Page})")]
    private partial void LogBoardsReturned(int count, int totalCount, int page);
}
