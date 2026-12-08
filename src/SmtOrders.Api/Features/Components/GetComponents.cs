using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Components;

public sealed partial class GetComponentsHandler(IComponentRepository repository, ILogger<GetComponentsHandler> logger) : IHandler
{
    private const string Operation = "Listing the components";

    public async Task<Result<PagedResponse<ComponentResponse>>> HandleAsync(ComponentQuery query, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Request(query) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var page = await repository.GetPageAsync(query, cancellationToken);

        LogComponentsReturned(page.Items.Count, page.TotalCount, page.Page);
        return page;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Returned {Count} of {TotalCount} components (page {Page})")]
    private partial void LogComponentsReturned(int count, int totalCount, int page);
}
