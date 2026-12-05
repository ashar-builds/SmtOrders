using Microsoft.Extensions.Logging;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Boards;

public sealed class UpdateBoardHandler(IBoardsApi api, ILogger<UpdateBoardHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(Guid id, UpdateBoardRequest request, CancellationToken cancellationToken) =>
        (await api.UpdateBoardAsync(id, request, cancellationToken).ToResultAsync()).Logged(logger, "Updating a board");
}
