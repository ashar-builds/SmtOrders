namespace SmtOrders.Client.Tests.Support;

internal static class Json
{
    public static string Id(Guid id) => $"{{\"id\":\"{id}\"}}";

    public static string Component(Guid id, string description, int quantity) =>
        $"{{\"id\":\"{id}\",\"description\":\"{description}\",\"quantity\":{quantity}}}";

    public static string Board(Guid id, string description, decimal length, decimal width, params string[] components) =>
        $"{{\"id\":\"{id}\",\"description\":\"{description}\",\"length\":{length.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"width\":{width.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"components\":[{string.Join(",", components)}]}}";

    public static string Order(Guid id, string description, string orderDate, params string[] boards) =>
        $"{{\"id\":\"{id}\",\"description\":\"{description}\",\"orderDate\":\"{orderDate}\",\"boards\":[{string.Join(",", boards)}]}}";

    public static string List(params string[] items) => $"[{string.Join(",", items)}]";

    public static string Reasons(params string[] reasons) => $"\"reasons\":[{string.Join(",", reasons.Select(reason => $"\"{reason}\""))}]";

    public static string Errors(string field, params string[] messages) =>
        $"\"errors\":{{\"{field}\":[{string.Join(",", messages.Select(message => $"\"{message}\""))}]}}";
}
