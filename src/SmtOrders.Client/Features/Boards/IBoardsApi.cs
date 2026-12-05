using Refit;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Client.Features.Boards;

public interface IBoardsApi
{
    [Get("/api/boards")]
    Task<IApiResponse<IReadOnlyList<BoardResponse>>> GetBoardsAsync(CancellationToken cancellationToken);

    [Post("/api/boards")]
    Task<IApiResponse<IdResponse>> CreateBoardAsync([Body] CreateBoardRequest request, CancellationToken cancellationToken);

    [Put("/api/boards/{id}")]
    Task<IApiResponse<IdResponse>> UpdateBoardAsync(Guid id, [Body] UpdateBoardRequest request, CancellationToken cancellationToken);

    [Delete("/api/boards/{id}")]
    Task<IApiResponse> DeleteBoardAsync(Guid id, CancellationToken cancellationToken);
}
