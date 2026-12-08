using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Common.Results;

public sealed record FieldValidationError(string Title, IReadOnlyDictionary<string, string[]> Errors) : ResultError(Title);

public sealed record UnavailableError(string Title) : ResultError(Title);

public sealed record UnexpectedError(string Title) : ResultError(Title);

public sealed record ThrottledError(string Title) : ResultError(Title);

public sealed record AccessError(string Title) : ResultError(Title);
