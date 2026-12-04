using SmtOrders.Api.Common.Validation;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Common.Validation;

[TestClass]
public sealed class NotEmptyGuidAttributeTests
{
    [TestMethod]
    public void Validate_RealId_IsValid() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(new Probe { Id = Guid.CreateVersion7() }));

    [TestMethod]
    public void Validate_EmptyId_IsInvalid() =>
        CollectionAssert.AreEqual(new[] { nameof(Probe.Id) }, ValidationAssert.InvalidMembers(new Probe { Id = Guid.Empty }).ToArray());

    [TestMethod]
    public void Validate_EmptyId_ExplainsWhatIsWrongAndNamesTheField()
    {
        var message = ValidationAssert.Messages(new Probe { Id = Guid.Empty }).Single();

        Assert.Contains("Id", message);
        Assert.Contains("must not be the empty id", message);
    }

    [TestMethod]
    public void Validate_NullOptionalId_IsValid() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(new OptionalProbe { Id = null }));

    [TestMethod]
    public void Validate_EmptyOptionalId_IsInvalid() =>
        CollectionAssert.AreEqual(new[] { nameof(OptionalProbe.Id) }, ValidationAssert.InvalidMembers(new OptionalProbe { Id = Guid.Empty }).ToArray());

    [TestMethod]
    public void Validate_RealOptionalId_IsValid() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(new OptionalProbe { Id = Guid.CreateVersion7() }));

    private sealed class Probe
    {
        [NotEmptyGuid]
        public Guid Id { get; init; }
    }

    private sealed class OptionalProbe
    {
        [NotEmptyGuid]
        public Guid? Id { get; init; }
    }
}
