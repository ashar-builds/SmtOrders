using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Boards;

public sealed class GetBoardByIdHandler(IBoardRepository repository) : IHandler
{
    public async Task<Result<BoardResponse>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        if (InputGuard.Id(id, nameof(id)) is { } invalid)
        {
            return invalid;
        }

        var board = await repository.GetDetailsAsync(id, cancellationToken);

        if (board is null)
        {
            return BoardErrors.NotFound(id);
        }

        return board.ToResponse();
    }
}
