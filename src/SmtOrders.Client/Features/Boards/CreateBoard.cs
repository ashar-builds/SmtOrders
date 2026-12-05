using Microsoft.Extensions.Logging;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Boards;

public sealed class CreateBoardHandler(IBoardsApi api, ILogger<CreateBoardHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(CreateBoardRequest request, CancellationToken cancellationToken) =>
        (await api.CreateBoardAsync(request, cancellationToken).ToResultAsync()).Logged(logger, "Creating a board");
}
