using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Boards;

public sealed class GetBoardsHandler(IBoardsApi api, ILogger<GetBoardsHandler> logger) : IHandler
{
    public async Task<Result<PagedResponse<BoardResponse>>> HandleAsync(ListRequest list, Guid? orderId, Guid? componentId, CancellationToken cancellationToken) =>
        (await api.GetBoardsAsync(list.Page, list.PageSize, list.Search, list.SortBy, list.Descending, orderId, componentId, cancellationToken)
            .ToResultAsync(logger)).Logged(logger, "Loading the boards");
}
