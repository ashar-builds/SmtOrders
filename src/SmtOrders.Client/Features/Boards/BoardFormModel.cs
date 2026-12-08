using SmtOrders.Contracts.Common;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using SmtOrders.Contracts.Boards;

namespace SmtOrders.Client.Features.Boards;

public sealed class BoardFormModel : IValidatableObject
{
    public string? Description { get; set; }

    public decimal Length { get; set; }

    public decimal Width { get; set; }

    /// <summary>The components chosen in the picker: the whole selection of a new board, or what to add to an existing one.</summary>
    [AllowNull]
    public IEnumerable<Guid> ComponentIds
    {
        get;
        set => field = value ?? [];
    } = [];

    public ISet<Guid> RemovedComponentIds { get; } = new HashSet<Guid>();

    /// <summary>How many components the board has now. Zero for a new board.</summary>
    public int CurrentComponentCount { get; init; }

    public static BoardFormModel From(BoardResponse? board) =>
        board is null
            ? new BoardFormModel()
            : new BoardFormModel
            {
                Description = board.Description,
                Length = board.Length,
                Width = board.Width,
                CurrentComponentCount = board.ComponentCount,
            };

    public CreateBoardRequest ToCreateRequest() =>
        new() { Description = Description ?? string.Empty, Length = Length, Width = Width, ComponentIds = ComponentIds.ToList() };

    public UpdateBoardRequest ToUpdateRequest() =>
        new() { Description = Description ?? string.Empty, Length = Length, Width = Width, AddComponentIds = ComponentIds.ToList(), RemoveComponentIds = RemovedComponentIds.ToList() };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CurrentComponentCount == 0)
        {
            yield break;
        }

        var added = ComponentIds.ToList();

        if (CurrentComponentCount - RemovedComponentIds.Count + added.Count <= 0)
        {
            yield return new ValidationResult("A board needs at least one component.", [nameof(ComponentIds)]);
        }

        if (added.Exists(RemovedComponentIds.Contains))
        {
            yield return new ValidationResult("A component cannot be both added and removed.", [nameof(ComponentIds)]);
        }

        if (added.Count > DomainRules.MaximumSelectionChange || RemovedComponentIds.Count > DomainRules.MaximumSelectionChange)
        {
            yield return new ValidationResult($"Add or remove at most {DomainRules.MaximumSelectionChange} components at a time.", [nameof(ComponentIds)]);
        }
    }
}
