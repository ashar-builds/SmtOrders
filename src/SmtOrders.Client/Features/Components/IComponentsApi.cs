using Refit;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;

namespace SmtOrders.Client.Features.Components;

public interface IComponentsApi
{
    [Get("/api/components")]
    Task<IApiResponse<PagedResponse<ComponentResponse>>> GetComponentsAsync(
        int page, int pageSize, string? search, string? sortBy, bool? descending, Guid? boardId, CancellationToken cancellationToken);

    [Post("/api/components")]
    Task<IApiResponse<IdResponse>> CreateComponentAsync([Body] CreateComponentRequest request, CancellationToken cancellationToken);

    [Put("/api/components/{id}")]
    Task<IApiResponse<IdResponse>> UpdateComponentAsync(Guid id, [Body] UpdateComponentRequest request, CancellationToken cancellationToken);

    [Delete("/api/components/{id}")]
    Task<IApiResponse> DeleteComponentAsync(Guid id, CancellationToken cancellationToken);
}
