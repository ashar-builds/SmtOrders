using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class OrderRequestValidationTests
{
    private static readonly DateTimeOffset Date = DateTimeOffset.UnixEpoch;

    private static readonly Guid[] OneBoard = [Guid.CreateVersion7()];

    private static CreateOrderRequest Create(string description = "Batch", IReadOnlyList<Guid>? boardIds = null) =>
        new() { Description = description, OrderDate = Date, BoardIds = boardIds ?? OneBoard };

    private static UpdateOrderRequest Update(string description = "Batch", IReadOnlyList<Guid>? boardIds = null) =>
        new() { Description = description, OrderDate = Date, AddBoardIds = boardIds ?? [] };

    [TestMethod]
    public void CreateOrderRequest_Valid_HasNoErrors() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(Create()));

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void CreateOrderRequest_BlankDescription_IsInvalid(string description) =>
        CollectionAssert.AreEqual(
            new[] { nameof(CreateOrderRequest.Description) },
            ValidationAssert.InvalidMembers(Create(description)).ToArray());

    [TestMethod]
    public void CreateOrderRequest_DescriptionAtMaximumLength_IsValid() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(Create(new string('a', DomainRules.DescriptionMaxLength))));

    [TestMethod]
    public void CreateOrderRequest_DescriptionTooLong_IsInvalid() =>
        CollectionAssert.AreEqual(
            new[] { nameof(CreateOrderRequest.Description) },
            ValidationAssert.InvalidMembers(Create(new string('a', DomainRules.DescriptionMaxLength + 1))).ToArray());

    [TestMethod]
    public void CreateOrderRequest_NoBoards_IsInvalid() =>
        CollectionAssert.AreEqual(
            new[] { nameof(CreateOrderRequest.BoardIds) },
            ValidationAssert.InvalidMembers(Create(boardIds: [])).ToArray());

    [TestMethod]
    public void CreateOrderRequest_DuplicateBoards_IsInvalid()
    {
        var id = Guid.CreateVersion7();

        CollectionAssert.AreEqual(
            new[] { nameof(CreateOrderRequest.BoardIds) },
            ValidationAssert.InvalidMembers(Create(boardIds: [id, id])).ToArray());
    }

    [TestMethod]
    public void UpdateOrderRequest_Valid_HasNoErrors() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(Update()));

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void UpdateOrderRequest_BlankDescription_IsInvalid(string description) =>
        CollectionAssert.AreEqual(
            new[] { nameof(UpdateOrderRequest.Description) },
            ValidationAssert.InvalidMembers(Update(description)).ToArray());

    [TestMethod]
    public void UpdateOrderRequest_DescriptionTooLong_IsInvalid() =>
        CollectionAssert.AreEqual(
            new[] { nameof(UpdateOrderRequest.Description) },
            ValidationAssert.InvalidMembers(Update(new string('a', DomainRules.DescriptionMaxLength + 1))).ToArray());

    [TestMethod]
    public void UpdateOrderRequest_WithoutChangesToTheBoards_IsValid() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(Update(boardIds: [])));

    [TestMethod]
    public void UpdateOrderRequest_AddingAndRemovingTheSameBoard_IsInvalid()
    {
        var id = Guid.CreateVersion7();
        var request = Update(boardIds: [id]) with { RemoveBoardIds = [id] };

        CollectionAssert.AreEqual(new[] { nameof(UpdateOrderRequest.AddBoardIds) }, ValidationAssert.InvalidMembers(request).ToArray());
    }

    [TestMethod]
    public void UpdateOrderRequest_MoreThanAHundredIds_IsInvalid()
    {
        var request = Update() with { RemoveBoardIds = Enumerable.Range(0, 101).Select(_ => Guid.CreateVersion7()).ToList() };

        CollectionAssert.AreEqual(new[] { nameof(UpdateOrderRequest.RemoveBoardIds) }, ValidationAssert.InvalidMembers(request).ToArray());
    }

    [TestMethod]
    public void UpdateOrderRequest_DuplicateBoards_IsInvalid()
    {
        var id = Guid.CreateVersion7();

        CollectionAssert.AreEqual(
            new[] { nameof(UpdateOrderRequest.AddBoardIds) },
            ValidationAssert.InvalidMembers(Update(boardIds: [id, id])).ToArray());
    }
}
