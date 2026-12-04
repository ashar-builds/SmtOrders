using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class OrderRequestValidationTests
{
    private static readonly DateTimeOffset Date = DateTimeOffset.UnixEpoch;

    [TestMethod]
    public void CreateOrderRequest_Valid_HasNoErrors() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(new CreateOrderRequest { Description = "Batch", OrderDate = Date }));

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void CreateOrderRequest_BlankDescription_IsInvalid(string description) =>
        CollectionAssert.AreEqual(
            new[] { nameof(CreateOrderRequest.Description) },
            ValidationAssert.InvalidMembers(new CreateOrderRequest { Description = description, OrderDate = Date }).ToArray());

    [TestMethod]
    public void CreateOrderRequest_DescriptionAtMaximumLength_IsValid() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(
            new CreateOrderRequest { Description = new string('a', DomainRules.DescriptionMaxLength), OrderDate = Date }));

    [TestMethod]
    public void CreateOrderRequest_DescriptionTooLong_IsInvalid() =>
        CollectionAssert.AreEqual(
            new[] { nameof(CreateOrderRequest.Description) },
            ValidationAssert.InvalidMembers(
                new CreateOrderRequest { Description = new string('a', DomainRules.DescriptionMaxLength + 1), OrderDate = Date }).ToArray());

    [TestMethod]
    public void UpdateOrderRequest_Valid_HasNoErrors() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(new UpdateOrderRequest { Description = "Batch", OrderDate = Date }));

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void UpdateOrderRequest_BlankDescription_IsInvalid(string description) =>
        CollectionAssert.AreEqual(
            new[] { nameof(UpdateOrderRequest.Description) },
            ValidationAssert.InvalidMembers(new UpdateOrderRequest { Description = description, OrderDate = Date }).ToArray());

    [TestMethod]
    public void UpdateOrderRequest_DescriptionTooLong_IsInvalid() =>
        CollectionAssert.AreEqual(
            new[] { nameof(UpdateOrderRequest.Description) },
            ValidationAssert.InvalidMembers(
                new UpdateOrderRequest { Description = new string('a', DomainRules.DescriptionMaxLength + 1), OrderDate = Date }).ToArray());
}
