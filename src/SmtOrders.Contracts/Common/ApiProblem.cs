namespace SmtOrders.Contracts.Common;

/// <summary>The body of an error response from the API, as problem details with the extensions the API adds.</summary>
/// <param name="Title">A short summary of the problem.</param>
/// <param name="Status">The HTTP status code of the response.</param>
/// <param name="Detail">A longer explanation of the problem, when there is one.</param>
/// <param name="Errors">The validation messages per field, present on a validation failure.</param>
/// <param name="Reasons">The reasons listed for a conflict, such as the parents that use a part.</param>
public sealed record ApiProblem(
    string? Title,
    int? Status,
    string? Detail,
    IReadOnlyDictionary<string, string[]>? Errors,
    IReadOnlyList<string>? Reasons);
