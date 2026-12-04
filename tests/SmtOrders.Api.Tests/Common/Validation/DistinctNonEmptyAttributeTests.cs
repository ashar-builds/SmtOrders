using SmtOrders.Api.Common.Validation;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Common.Validation;

[TestClass]
public sealed class DistinctNonEmptyAttributeTests
{
    private static readonly Guid First = Guid.CreateVersion7();

    private static readonly Guid Second = Guid.CreateVersion7();

    [TestMethod]
    public void Validate_OneId_IsValid() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(new Probe { Ids = [First] }));

    [TestMethod]
    public void Validate_SeveralDistinctIds_IsValid() =>
        Assert.IsEmpty(ValidationAssert.InvalidMembers(new Probe { Ids = [First, Second] }));

    [TestMethod]
    public void Validate_EmptyList_IsInvalid() =>
        CollectionAssert.AreEqual(new[] { nameof(Probe.Ids) }, ValidationAssert.InvalidMembers(new Probe { Ids = [] }).ToArray());

    [TestMethod]
    public void Validate_Null_IsInvalid() =>
        CollectionAssert.AreEqual(new[] { nameof(Probe.Ids) }, ValidationAssert.InvalidMembers(new Probe { Ids = null! }).ToArray());

    [TestMethod]
    public void Validate_DuplicateIds_IsInvalid() =>
        CollectionAssert.AreEqual(new[] { nameof(Probe.Ids) }, ValidationAssert.InvalidMembers(new Probe { Ids = [First, Second, First] }).ToArray());

    [TestMethod]
    public void Validate_ListContainingTheEmptyId_IsInvalid() =>
        CollectionAssert.AreEqual(new[] { nameof(Probe.Ids) }, ValidationAssert.InvalidMembers(new Probe { Ids = [First, Guid.Empty] }).ToArray());

    [TestMethod]
    public void Validate_ListContainingTheEmptyId_ExplainsThatTheEmptyIdIsNotAllowed()
    {
        var message = ValidationAssert.Messages(new Probe { Ids = [Guid.Empty] }).Single();

        Assert.Contains("empty id", message);
    }

    [TestMethod]
    public void Validate_EmptyList_ExplainsThatAtLeastOneIdIsNeeded()
    {
        var message = ValidationAssert.Messages(new Probe { Ids = [] }).Single();

        Assert.Contains("at least one", message);
    }

    [TestMethod]
    public void Validate_DuplicateIds_ExplainsThatDuplicatesAreNotAllowed()
    {
        var message = ValidationAssert.Messages(new Probe { Ids = [First, First] }).Single();

        Assert.Contains("duplicate", message);
    }

    private sealed class Probe
    {
        [DistinctNonEmpty]
        public required IReadOnlyList<Guid> Ids { get; init; }
    }
}
