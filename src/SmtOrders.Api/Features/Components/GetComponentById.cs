using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Components;

public sealed partial class GetComponentByIdHandler(IComponentRepository repository, ILogger<GetComponentByIdHandler> logger) : IHandler
{
    private const string Operation = "Reading a component";

    public async Task<Result<ComponentResponse>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Id(id, nameof(id)) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var component = await repository.GetAsync(id, cancellationToken);

        if (component is null)
        {
            logger.NotFound(Operation, id);
            return ComponentErrors.NotFound(id);
        }

        LogComponentReturned(id);
        return component.ToResponse();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Component {ComponentId} was returned")]
    private partial void LogComponentReturned(Guid componentId);
}
