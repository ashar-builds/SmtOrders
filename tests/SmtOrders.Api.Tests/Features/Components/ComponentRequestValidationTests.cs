using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class ComponentRequestValidationTests
{
    private static CreateComponentRequest Create(string description = "Resistor", int quantity = 1) => new()
    {
        Description = description,
        Quantity = quantity,
    };

    private static UpdateComponentRequest Update(string description = "Resistor", int quantity = 1) => new()
    {
        Description = description,
        Quantity = quantity,
    };

    [TestMethod]
    [DataRow(1)]
    [DataRow(100_000)]
    public void ComponentRequests_QuantityWithinLimits_AreValid(int quantity)
    {
        Assert.IsEmpty(ValidationAssert.InvalidMembers(Create(quantity: quantity)));
        Assert.IsEmpty(ValidationAssert.InvalidMembers(Update(quantity: quantity)));
    }

    [TestMethod]
    [DataRow(100_001)]
    [DataRow(int.MaxValue)]
    public void ComponentRequests_QuantityAboveMaximum_AreInvalid(int quantity)
    {
        CollectionAssert.AreEqual(
            new[] { nameof(CreateComponentRequest.Quantity) },
            ValidationAssert.InvalidMembers(Create(quantity: quantity)).ToArray());
        CollectionAssert.AreEqual(
            new[] { nameof(UpdateComponentRequest.Quantity) },
            ValidationAssert.InvalidMembers(Update(quantity: quantity)).ToArray());
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void CreateComponentRequest_QuantityBelowMinimum_IsInvalid(int quantity) =>
        CollectionAssert.AreEqual(
            new[] { nameof(CreateComponentRequest.Quantity) },
            ValidationAssert.InvalidMembers(Create(quantity: quantity)).ToArray());

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void CreateComponentRequest_BlankDescription_IsInvalid(string description) =>
        CollectionAssert.AreEqual(
            new[] { nameof(CreateComponentRequest.Description) },
            ValidationAssert.InvalidMembers(Create(description: description)).ToArray());

    [TestMethod]
    public void CreateComponentRequest_DescriptionTooLong_IsInvalid() =>
        CollectionAssert.AreEqual(
            new[] { nameof(CreateComponentRequest.Description) },
            ValidationAssert.InvalidMembers(Create(description: new string('a', DomainRules.DescriptionMaxLength + 1))).ToArray());

    [TestMethod]
    public void UpdateComponentRequest_Valid_HasNoErrors() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(Update()));

    [TestMethod]
    [DataRow(0)]
    [DataRow(-10)]
    public void UpdateComponentRequest_QuantityBelowMinimum_IsInvalid(int quantity) =>
        CollectionAssert.AreEqual(
            new[] { nameof(UpdateComponentRequest.Quantity) },
            ValidationAssert.InvalidMembers(Update(quantity: quantity)).ToArray());

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void UpdateComponentRequest_BlankDescription_IsInvalid(string description) =>
        CollectionAssert.AreEqual(
            new[] { nameof(UpdateComponentRequest.Description) },
            ValidationAssert.InvalidMembers(Update(description: description)).ToArray());

    [TestMethod]
    public void UpdateComponentRequest_DescriptionTooLong_IsInvalid() =>
        CollectionAssert.AreEqual(
            new[] { nameof(UpdateComponentRequest.Description) },
            ValidationAssert.InvalidMembers(Update(description: new string('a', DomainRules.DescriptionMaxLength + 1))).ToArray());
}
