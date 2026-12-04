using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Features.Boards;

public sealed partial class DeleteBoardHandler(IBoardRepository repository, ILogger<DeleteBoardHandler> logger) : IHandler
{
    public async Task<Result<Unit>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var board = await repository.GetWithComponentsAsync(id, cancellationToken);

        if (board is null)
        {
            return BoardErrors.NotFound(id);
        }

        if (board.Components.Count > 0)
        {
            LogDeleteBlocked(id, board.Components.Count);
            return BoardErrors.HasComponents(board);
        }

        repository.Remove(board);
        await repository.SaveChangesAsync(cancellationToken);

        LogBoardDeleted(id);
        return Unit.Value;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Board {BoardId} was deleted")]
    private partial void LogBoardDeleted(Guid boardId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Board {BoardId} was not deleted because it still has {ComponentCount} components")]
    private partial void LogDeleteBlocked(Guid boardId, int componentCount);
}
