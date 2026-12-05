namespace SmtOrders.Contracts.Components;

/// <summary>A component that can be used on any number of boards.</summary>
/// <param name="Id">The identifier of the component.</param>
/// <param name="Description">The description of the component.</param>
/// <param name="Quantity">The quantity recorded for the component.</param>
public sealed record ComponentResponse(Guid Id, string Description, int Quantity);
