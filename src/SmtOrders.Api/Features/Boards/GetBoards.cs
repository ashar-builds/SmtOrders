using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Boards;

public sealed class GetBoardsHandler(IBoardRepository repository) : IHandler
{
    public async Task<Result<IReadOnlyList<BoardResponse>>> HandleAsync(Guid? orderId, CancellationToken cancellationToken)
    {
        if (InputGuard.OptionalId(orderId, nameof(orderId)) is { } invalid)
        {
            return invalid;
        }

        var boards = await repository.GetAllDetailsAsync(orderId, cancellationToken);

        IReadOnlyList<BoardResponse> responses = boards.Select(board => board.ToResponse()).ToList();
        return responses;
    }
}
