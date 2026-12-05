using Microsoft.Extensions.Logging;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Boards;

public sealed class DeleteBoardHandler(IBoardsApi api, ILogger<DeleteBoardHandler> logger) : IHandler
{
    public async Task<Result<Unit>> HandleAsync(Guid id, CancellationToken cancellationToken) =>
        (await api.DeleteBoardAsync(id, cancellationToken).ToResultAsync()).Logged(logger, "Deleting a board");
}
