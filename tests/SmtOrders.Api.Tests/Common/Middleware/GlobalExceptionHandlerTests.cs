using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Common.Middleware;

namespace SmtOrders.Api.Tests.Common.Middleware;

[TestClass]
public sealed class GlobalExceptionHandlerTests(TestContext testContext)
{
    private readonly FakeLogger<GlobalExceptionHandler> logger = new();

    private readonly IProblemDetailsService problemDetailsService = Substitute.For<IProblemDetailsService>();

    private ProblemDetailsContext? written;

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task TryHandleAsync_UnexpectedException_Writes500AndLogsError()
    {
        var context = CreateHttpContext();
        var exception = new InvalidOperationException("secret connection details");

        var handled = await CreateHandler().TryHandleAsync(context, exception, CancellationToken);

        Assert.IsTrue(handled);
        Assert.AreEqual(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.AreEqual(StatusCodes.Status500InternalServerError, written!.ProblemDetails.Status);
        Assert.AreEqual("An unexpected error occurred.", written.ProblemDetails.Title);
        Assert.AreSame(exception, written.Exception);
        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual(LogLevel.Error, record.Level);
        Assert.AreSame(exception, record.Exception);
    }

    [TestMethod]
    public async Task TryHandleAsync_UnexpectedException_DoesNotLeakExceptionMessage()
    {
        var exception = new InvalidOperationException("secret connection details");

        await CreateHandler().TryHandleAsync(CreateHttpContext(), exception, CancellationToken);

        Assert.IsNull(written!.ProblemDetails.Detail);
        Assert.DoesNotContain("secret", written.ProblemDetails.Title!);
    }

    [TestMethod]
    public async Task TryHandleAsync_BadHttpRequest_UsesItsStatusCodeAndLogsWarning()
    {
        var context = CreateHttpContext();
        var exception = new BadHttpRequestException("bad body", StatusCodes.Status400BadRequest);

        await CreateHandler().TryHandleAsync(context, exception, CancellationToken);

        Assert.AreEqual(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.AreEqual(StatusCodes.Status400BadRequest, written!.ProblemDetails.Status);
        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual(LogLevel.Warning, record.Level);
        Assert.IsNull(record.Exception);
    }

    [TestMethod]
    public async Task TryHandleAsync_CancelledByClient_Writes499()
    {
        using var aborted = new CancellationTokenSource();
        var context = CreateHttpContext();
        context.RequestAborted = aborted.Token;
        await aborted.CancelAsync();

        await CreateHandler().TryHandleAsync(context, new OperationCanceledException(), CancellationToken);

        Assert.AreEqual(GlobalExceptionHandler.ClientClosedRequestStatusCode, context.Response.StatusCode);
        Assert.AreEqual(LogLevel.Warning, Assert.ContainsSingle(logger.Collector.GetSnapshot()).Level);
    }

    [TestMethod]
    public async Task TryHandleAsync_CancellationNotFromClient_Writes500()
    {
        var context = CreateHttpContext();

        await CreateHandler().TryHandleAsync(context, new OperationCanceledException(), CancellationToken);

        Assert.AreEqual(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
    }

    [TestMethod]
    public async Task TryHandleAsync_WhenProblemDetailsCannotBeWritten_ReturnsFalse()
    {
        var handler = CreateHandler();
        problemDetailsService.TryWriteAsync(Arg.Any<ProblemDetailsContext>()).Returns(false);

        var handled = await handler.TryHandleAsync(CreateHttpContext(), new InvalidOperationException(), CancellationToken);

        Assert.IsFalse(handled);
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/api/orders";
        return context;
    }

    private GlobalExceptionHandler CreateHandler()
    {
        problemDetailsService
            .TryWriteAsync(Arg.Do<ProblemDetailsContext>(context => written = context))
            .Returns(true);

        return new GlobalExceptionHandler(problemDetailsService, logger);
    }
}
