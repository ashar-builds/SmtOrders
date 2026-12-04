using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class BoardRequestValidationTests
{
    private static CreateBoardRequest Create(string description = "Board", string length = "10", string width = "5") => new()
    {
        OrderId = Guid.CreateVersion7(),
        Description = description,
        Length = ValidationAssert.Dec(length),
        Width = ValidationAssert.Dec(width),
    };

    private static UpdateBoardRequest Update(string description = "Board", string length = "10", string width = "5") => new()
    {
        Description = description,
        Length = ValidationAssert.Dec(length),
        Width = ValidationAssert.Dec(width),
    };

    [TestMethod]
    public void CreateBoardRequest_Valid_HasNoErrors() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(Create()));

    [TestMethod]
    [DataRow("0.001")]
    [DataRow("999999999999999.999")]
    public void CreateBoardRequest_DimensionsAtLimits_AreValid(string dimension) =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(Create(length: dimension, width: dimension)));

    [TestMethod]
    [DataRow("0")]
    [DataRow("-1")]
    [DataRow("0.0001")]
    [DataRow("1000000000000000")]
    public void CreateBoardRequest_DimensionOutsideLimits_ReportsLengthAndWidth(string dimension)
    {
        var invalid = ValidationAssert.InvalidMembers(Create(length: dimension, width: dimension));

        CollectionAssert.AreEquivalent(new[] { nameof(CreateBoardRequest.Length), nameof(CreateBoardRequest.Width) }, invalid.ToArray());
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void CreateBoardRequest_BlankDescription_IsInvalid(string description) =>
        CollectionAssert.AreEqual(
            new[] { nameof(CreateBoardRequest.Description) },
            ValidationAssert.InvalidMembers(Create(description: description)).ToArray());

    [TestMethod]
    public void CreateBoardRequest_DescriptionTooLong_IsInvalid() =>
        CollectionAssert.AreEqual(
            new[] { nameof(CreateBoardRequest.Description) },
            ValidationAssert.InvalidMembers(Create(description: new string('a', DomainRules.DescriptionMaxLength + 1))).ToArray());

    [TestMethod]
    public void UpdateBoardRequest_Valid_HasNoErrors() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(Update()));

    [TestMethod]
    [DataRow("0")]
    [DataRow("-5")]
    public void UpdateBoardRequest_NonPositiveDimension_ReportsLengthAndWidth(string dimension)
    {
        var invalid = ValidationAssert.InvalidMembers(Update(length: dimension, width: dimension));

        CollectionAssert.AreEquivalent(new[] { nameof(UpdateBoardRequest.Length), nameof(UpdateBoardRequest.Width) }, invalid.ToArray());
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void UpdateBoardRequest_BlankDescription_IsInvalid(string description) =>
        CollectionAssert.AreEqual(
            new[] { nameof(UpdateBoardRequest.Description) },
            ValidationAssert.InvalidMembers(Update(description: description)).ToArray());

    [TestMethod]
    public void UpdateBoardRequest_DescriptionTooLong_IsInvalid() =>
        CollectionAssert.AreEqual(
            new[] { nameof(UpdateBoardRequest.Description) },
            ValidationAssert.InvalidMembers(Update(description: new string('a', DomainRules.DescriptionMaxLength + 1))).ToArray());
}
