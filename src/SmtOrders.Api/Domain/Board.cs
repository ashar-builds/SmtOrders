namespace SmtOrders.Api.Domain;

public sealed class Board : IEntity
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid OrderId { get; init; }

    public required string Description { get; set; }

    public required decimal Length { get; set; }

    public required decimal Width { get; set; }

    public Order? Order { get; init; }

    public ICollection<Component> Components { get; } = [];
}
