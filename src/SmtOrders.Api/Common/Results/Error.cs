namespace SmtOrders.Api.Common.Results;

public abstract record ResultError(string Title);

public sealed record NotFoundError(string Title) : ResultError(Title);

public sealed record ValidationError(string Title, IReadOnlyList<string> Reasons) : ResultError(Title);

public sealed record ConflictError(string Title, IReadOnlyList<string> Reasons) : ResultError(Title);
