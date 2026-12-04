namespace SmtOrders.Api.Domain;

public sealed class Component : IEntity
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid BoardId { get; init; }

    public required string Description { get; set; }

    public required int Quantity { get; set; }

    public Board? Board { get; init; }
}
