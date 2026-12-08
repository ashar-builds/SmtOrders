using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Boards;

public sealed partial class GetBoardByIdHandler(IBoardRepository repository, ILogger<GetBoardByIdHandler> logger) : IHandler
{
    private const string Operation = "Reading a board";

    public async Task<Result<BoardResponse>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Id(id, nameof(id)) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var board = await repository.GetDetailsAsync(id, cancellationToken);

        if (board is null)
        {
            logger.NotFound(Operation, id);
            return BoardErrors.NotFound(id);
        }

        LogBoardReturned(id);
        return board.ToResponse();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Board {BoardId} was returned")]
    private partial void LogBoardReturned(Guid boardId);
}
