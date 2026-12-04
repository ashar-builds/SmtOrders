using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;

namespace SmtOrders.Api.Features.Boards;

/// <summary>A board together with the components it uses. A board can be used by any number of orders.</summary>
/// <param name="Id">The identifier of the board.</param>
/// <param name="Description">The description of the board.</param>
/// <param name="Length">The length of the board in millimetres.</param>
/// <param name="Width">The width of the board in millimetres.</param>
/// <param name="Components">The components the board uses.</param>
public sealed record BoardResponse(
    Guid Id,
    string Description,
    decimal Length,
    decimal Width,
    IReadOnlyList<ComponentResponse> Components);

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
