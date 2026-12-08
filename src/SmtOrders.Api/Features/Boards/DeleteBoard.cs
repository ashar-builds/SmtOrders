using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Boards;

public sealed partial class DeleteBoardHandler(IBoardRepository repository, ILogger<DeleteBoardHandler> logger) : IHandler
{
    private const string Operation = "Deleting a board";

    public async Task<Result<Unit>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Id(id, nameof(id)) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var board = await repository.FindAsync(id, cancellationToken);

        if (board is null)
        {
            logger.NotFound(Operation, id);
            return BoardErrors.NotFound(id);
        }

        if (await repository.IsUsedByAnOrderAsync(id, cancellationToken))
        {
            LogDeleteBlocked(id);
            return BoardErrors.InUse();
        }

        repository.Remove(board);
        logger.Saving(Operation);
        await repository.SaveChangesAsync(cancellationToken);

        LogBoardDeleted(id);
        return Unit.Value;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Board {BoardId} was deleted")]
    private partial void LogBoardDeleted(Guid boardId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Board {BoardId} was not deleted because it is used by orders")]
    private partial void LogDeleteBlocked(Guid boardId);
}
