namespace SmtOrders.Contracts.Common;

public static class RequestHeaders
{
    /// <summary>Identifies one request, so that the client's and the server's log lines about it can be matched.</summary>
    public const string RequestId = "X-Request-ID";
}
