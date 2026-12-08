namespace SmtOrders.Contracts.Orders;

/// <summary>An order. Its boards are listed separately, through the boards endpoint.</summary>
/// <param name="Id">The identifier of the order.</param>
/// <param name="Description">The description of the order.</param>
/// <param name="OrderDate">The date and time at which the order was placed.</param>
/// <param name="BoardCount">How many boards the order includes.</param>
public sealed record OrderResponse(Guid Id, string Description, DateTimeOffset OrderDate, int BoardCount);
