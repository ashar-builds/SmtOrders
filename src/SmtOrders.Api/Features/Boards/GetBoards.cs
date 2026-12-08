using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Boards;

public sealed partial class GetBoardsHandler(IBoardRepository repository, ILogger<GetBoardsHandler> logger) : IHandler
{
    private const string Operation = "Listing the boards";

    public async Task<Result<IReadOnlyList<BoardResponse>>> HandleAsync(Guid? orderId, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.OptionalId(orderId, nameof(orderId)) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var boards = await repository.GetAllDetailsAsync(orderId, cancellationToken);

        IReadOnlyList<BoardResponse> responses = boards.Select(board => board.ToResponse()).ToList();
        LogBoardsReturned(boards.Count, orderId);
        return responses;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Count} boards were returned (order filter: {OrderId})")]
    private partial void LogBoardsReturned(int count, Guid? orderId);
}
