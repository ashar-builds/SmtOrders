using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Tests.Common.Results;

[TestClass]
public sealed class ResultTests
{
    [TestMethod]
    public void Match_WithValue_InvokesSuccessBranch()
    {
        Result<int> result = 42;

        var text = result.Match(value => $"ok {value}", error => $"error {error.Title}");

        Assert.AreEqual("ok 42", text);
    }

    [TestMethod]
    public void Match_WithError_InvokesFailureBranch()
    {
        Result<int> result = new NotFoundError("missing");

        var text = result.Match(value => $"ok {value}", error => $"error {error.Title}");

        Assert.AreEqual("error missing", text);
    }

    [TestMethod]
    public void Match_WithUnitValue_InvokesSuccessBranch()
    {
        Result<Unit> result = Unit.Value;

        var succeeded = result.Match(_ => true, _ => false);

        Assert.IsTrue(succeeded);
    }

    [TestMethod]
    public void Match_WithConflictError_PassesTheSameErrorInstance()
    {
        var conflict = new ConflictError("blocked", ["first reason", "second reason"]);
        Result<string> result = conflict;

        var received = result.Match<ResultError?>(_ => null, error => error);

        Assert.AreSame(conflict, received);
    }

    [TestMethod]
    public void Match_WithDefaultResult_ThrowsInvalidOperation()
    {
        Result<int> result = default;

        Assert.ThrowsExactly<InvalidOperationException>(() => result.Match(value => value, _ => -1));
    }
}
