using Microsoft.AspNetCore.Components.Forms;
using SmtOrders.Client.Common.Results;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Common.Forms;

public sealed class FormSubmitter(EditContext editContext)
{
    private const string FormTitle = "Check the highlighted fields.";

    private readonly ValidationMessageStore messages = new(editContext);

    public async Task<ResultError?> SubmitAsync(object model, object request, Func<Task<Result<IdResponse>>> send)
    {
        messages.Clear();

        var problems = RequestValidation.Validate(model, request);
        if (problems.Count > 0)
        {
            Show(problems);
            return new FieldValidationError(FormTitle, problems);
        }

        var result = await send();
        if (result.Value is not ResultError error)
        {
            return null;
        }

        if (error is FieldValidationError rejected)
        {
            Show(rejected.Errors);
        }

        return error;
    }

    public void Revalidate(FieldIdentifier field, object model, object request)
    {
        messages.Clear(field);

        if (RequestValidation.Validate(model, request).TryGetValue(field.FieldName, out var problems))
        {
            messages.Add(field, problems);
        }

        editContext.NotifyValidationStateChanged();
    }

    private void Show(IReadOnlyDictionary<string, string[]> problems)
    {
        foreach (var (field, fieldMessages) in problems)
        {
            messages.Add(editContext.Field(field), fieldMessages);
        }

        editContext.NotifyValidationStateChanged();
    }
}
