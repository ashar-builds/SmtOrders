using Microsoft.Extensions.Logging;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Boards;

public sealed class GetBoardsHandler(IBoardsApi api, ILogger<GetBoardsHandler> logger) : IHandler
{
    public async Task<Result<IReadOnlyList<BoardResponse>>> HandleAsync(CancellationToken cancellationToken) =>
        (await api.GetBoardsAsync(cancellationToken).ToResultAsync()).Logged(logger, "Loading the boards");
}
