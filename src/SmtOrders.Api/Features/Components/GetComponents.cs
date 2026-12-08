using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Components;

public sealed partial class GetComponentsHandler(IComponentRepository repository, ILogger<GetComponentsHandler> logger) : IHandler
{
    private const string Operation = "Listing the components";

    public async Task<Result<IReadOnlyList<ComponentResponse>>> HandleAsync(Guid? boardId, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.OptionalId(boardId, nameof(boardId)) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var components = await repository.GetAllAsync(boardId, cancellationToken);

        IReadOnlyList<ComponentResponse> responses = components.Select(component => component.ToResponse()).ToList();
        LogComponentsReturned(components.Count, boardId);
        return responses;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Count} components were returned (board filter: {BoardId})")]
    private partial void LogComponentsReturned(int count, Guid? boardId);
}
