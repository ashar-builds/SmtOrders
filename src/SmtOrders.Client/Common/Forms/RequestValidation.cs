using System.ComponentModel.DataAnnotations;

namespace SmtOrders.Client.Common.Forms;

internal static class RequestValidation
{
    public static IReadOnlyDictionary<string, string[]> Validate(params object[] subjects)
    {
        var messages = new Dictionary<string, List<string>>();

        foreach (var subject in subjects)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(subject, new ValidationContext(subject), results, validateAllProperties: true);

            foreach (var result in results)
            {
                foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
                {
                    if (!messages.TryGetValue(member, out var list))
                    {
                        messages[member] = list = [];
                    }

                    list.Add(result.ErrorMessage ?? "The value is invalid.");
                }
            }
        }

        return messages.ToDictionary(pair => pair.Key, pair => pair.Value.Distinct().ToArray());
    }
}
