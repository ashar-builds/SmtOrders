using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Features.Components;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Common.Handlers;

[TestClass]
public sealed class InputGuardTests
{
    [TestMethod]
    public void Id_RealId_ReturnsNothing() =>
        Assert.IsNull(InputGuard.Id(Guid.CreateVersion7(), "id"));

    [TestMethod]
    public void Id_EmptyId_ReturnsValidationErrorNamingTheField()
    {
        var error = InputGuard.Id(Guid.Empty, "boardId");

        Assert.IsNotNull(error);
        Assert.Contains("boardId", Assert.ContainsSingle(error.Reasons));
        Assert.Contains("empty id", error.Reasons[0]);
    }

    [TestMethod]
    public void OptionalId_Null_ReturnsNothing() =>
        Assert.IsNull(InputGuard.OptionalId(null, "orderId"));

    [TestMethod]
    public void OptionalId_RealId_ReturnsNothing() =>
        Assert.IsNull(InputGuard.OptionalId(Guid.CreateVersion7(), "orderId"));

    [TestMethod]
    public void OptionalId_EmptyId_ReturnsValidationError()
    {
        var error = InputGuard.OptionalId(Guid.Empty, "orderId");

        Assert.IsNotNull(error);
        Assert.Contains("orderId", Assert.ContainsSingle(error.Reasons));
    }

    [TestMethod]
    public void Request_Null_ReturnsValidationErrorSayingItIsRequired()
    {
        var error = InputGuard.Request(null);

        Assert.IsNotNull(error);
        Assert.Contains("required", Assert.ContainsSingle(error.Reasons));
    }

    [TestMethod]
    public void Request_Valid_ReturnsNothing() =>
        Assert.IsNull(InputGuard.Request(new CreateComponentRequest { Description = "Resistor", Quantity = 1 }));

    [TestMethod]
    public void Request_WithSeveralInvalidFields_ReturnsOneReasonPerProblem()
    {
        var error = InputGuard.Request(new CreateComponentRequest { Description = "   ", Quantity = 0 });

        Assert.IsNotNull(error);
        Assert.HasCount(2, error.Reasons);
        Assert.IsTrue(error.Reasons.Any(reason => reason.Contains("Description", StringComparison.Ordinal)));
        Assert.IsTrue(error.Reasons.Any(reason => reason.Contains("Quantity", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void Combine_NothingWrong_ReturnsNothing() =>
        Assert.IsNull(InputGuard.Combine(null, null));

    [TestMethod]
    public void Combine_OneProblem_ReturnsItsReasons()
    {
        var combined = InputGuard.Combine(null, InputGuard.Id(Guid.Empty, "id"));

        Assert.IsNotNull(combined);
        Assert.ContainsSingle(combined.Reasons);
    }

    [TestMethod]
    public void Combine_SeveralProblems_MergesEveryReasonInOrder()
    {
        var combined = InputGuard.Combine(
            InputGuard.Id(Guid.Empty, "id"),
            InputGuard.Request(new CreateComponentRequest { Description = "Resistor", Quantity = 0 }));

        Assert.IsNotNull(combined);
        Assert.HasCount(2, combined.Reasons);
        Assert.Contains("id", combined.Reasons[0]);
        Assert.Contains("Quantity", combined.Reasons[1]);
    }

    [TestMethod]
    public void Results_AreValidationErrors()
    {
        ResultError? error = InputGuard.Id(Guid.Empty, "id");

        Assert.IsInstanceOfType<ValidationError>(error);
    }
}
