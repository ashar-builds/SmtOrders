using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;
using SmtOrders.Contracts.Boards;

namespace SmtOrders.Api.Features.Boards;

internal static class BoardMapping
{
    public static BoardResponse ToResponse(this Board board) =>
        new(
            board.Id,
            board.Description,
            board.Length,
            board.Width,
            board.Components.Select(component => component.ToResponse()).ToList());
}
