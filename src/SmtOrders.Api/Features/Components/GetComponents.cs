using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Features.Components;

public sealed class GetComponentsHandler(IComponentRepository repository) : IHandler
{
    public async Task<Result<IReadOnlyList<ComponentResponse>>> HandleAsync(Guid? boardId, CancellationToken cancellationToken)
    {
        var components = await repository.GetAllAsync(boardId, cancellationToken);

        IReadOnlyList<ComponentResponse> responses = components.Select(component => component.ToResponse()).ToList();
        return responses;
    }
}
