using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Components;

public sealed class GetComponentByIdHandler(IComponentRepository repository) : IHandler
{
    public async Task<Result<ComponentResponse>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        if (InputGuard.Id(id, nameof(id)) is { } invalid)
        {
            return invalid;
        }

        var component = await repository.GetAsync(id, cancellationToken);

        if (component is null)
        {
            return ComponentErrors.NotFound(id);
        }

        return component.ToResponse();
    }
}
