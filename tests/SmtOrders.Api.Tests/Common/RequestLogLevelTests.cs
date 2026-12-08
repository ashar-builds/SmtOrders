using Microsoft.AspNetCore.Http;
using Serilog.Events;
using SmtOrders.Api.Common.Logging;

namespace SmtOrders.Api.Tests.Common;

[TestClass]
public sealed class RequestLogLevelTests
{
    [TestMethod]
    [DataRow("/api/orders", 200, LogEventLevel.Information)]
    [DataRow("/api/orders", 404, LogEventLevel.Warning)]
    [DataRow("/api/orders", 499, LogEventLevel.Information)]
    [DataRow("/api/orders", 500, LogEventLevel.Error)]
    [DataRow("/health/ready", 200, LogEventLevel.Debug)]
    [DataRow("/health/live", 200, LogEventLevel.Debug)]
    [DataRow("/health/ready", 503, LogEventLevel.Error)]
    [DataRow("/healthy-things", 200, LogEventLevel.Information)]
    public void For_ChoosesTheLevelFromThePathAndTheStatus(string path, int status, LogEventLevel expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Response.StatusCode = status;

        Assert.AreEqual(expected, RequestLogLevel.For(context, 1, null));
    }

    [TestMethod]
    public void For_APreflightRequest_IsRoutine()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "OPTIONS";
        context.Request.Path = "/api/orders";

        Assert.AreEqual(LogEventLevel.Debug, RequestLogLevel.For(context, 1, null));
        Assert.AreEqual(Microsoft.Extensions.Logging.LogLevel.Debug, RequestLogLevel.ForArrival(context.Request));
    }

    [TestMethod]
    public void For_WithAnException_IsAnErrorEvenForAHealthPath()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/health/ready";

        Assert.AreEqual(LogEventLevel.Error, RequestLogLevel.For(context, 1, new InvalidOperationException("boom")));
    }
}
