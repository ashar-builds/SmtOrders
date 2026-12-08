namespace SmtOrders.Contracts.Boards;

/// <summary>A board. Its components are listed separately, through the components endpoint.</summary>
/// <param name="Id">The identifier of the board.</param>
/// <param name="Description">The description of the board.</param>
/// <param name="Length">The length of the board in millimetres.</param>
/// <param name="Width">The width of the board in millimetres.</param>
/// <param name="ComponentCount">How many components the board uses.</param>
public sealed record BoardResponse(Guid Id, string Description, decimal Length, decimal Width, int ComponentCount);
