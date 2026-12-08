using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Components;

public sealed class GetComponentsHandler(IComponentsApi api, ILogger<GetComponentsHandler> logger) : IHandler
{
    public async Task<Result<PagedResponse<ComponentResponse>>> HandleAsync(ListRequest list, Guid? boardId, CancellationToken cancellationToken) =>
        (await api.GetComponentsAsync(list.Page, list.PageSize, list.Search, list.SortBy, list.Descending, boardId, cancellationToken)
            .ToResultAsync(logger)).Logged(logger, "Loading the components");
}
