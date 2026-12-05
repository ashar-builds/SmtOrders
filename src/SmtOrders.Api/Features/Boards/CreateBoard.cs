using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Boards;

public sealed partial class CreateBoardHandler(
    IBoardRepository boards,
    IComponentRepository components,
    ILogger<CreateBoardHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(CreateBoardRequest request, CancellationToken cancellationToken)
    {
        if (InputGuard.Request(request) is { } invalid)
        {
            return invalid;
        }

        var selected = await components.GetByIdsAsync(request.ComponentIds.ToList(), cancellationToken);
        var missing = Selection.Missing(request.ComponentIds, selected);

        if (missing.Count > 0)
        {
            return ComponentErrors.NotFound(missing);
        }

        var board = new Board
        {
            Description = request.Description,
            Length = request.Length,
            Width = request.Width,
        };
        board.ReplaceComponents(selected);

        boards.Add(board);
        await boards.SaveChangesAsync(cancellationToken);

        LogBoardCreated(board.Id, selected.Count);
        return new IdResponse(board.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Board {BoardId} was created with {ComponentCount} components")]
    private partial void LogBoardCreated(Guid boardId, int componentCount);
}
