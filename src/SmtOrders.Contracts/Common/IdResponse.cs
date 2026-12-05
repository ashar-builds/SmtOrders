namespace SmtOrders.Contracts.Common;

/// <summary>Identifies the entity that a write operation created or changed.</summary>
/// <param name="Id">The identifier of the entity.</param>
public sealed record IdResponse(Guid Id);
