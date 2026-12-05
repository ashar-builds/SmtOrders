using System.ComponentModel.DataAnnotations;
using SmtOrders.Client.Common.Forms;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Components;

namespace SmtOrders.Client.Tests.Common;

[TestClass]
public sealed class RequestValidationTests
{
    [TestMethod]
    public void Validate_ValidRequest_HasNoMessages() =>
        Assert.IsEmpty(RequestValidation.Validate(new CreateComponentRequest { Description = "Resistor", Quantity = 5 }));

    [TestMethod]
    public void Validate_InvalidRequest_ReportsEveryFieldByNameWithTheContractsMessages()
    {
        var messages = RequestValidation.Validate(new CreateComponentRequest { Description = " ", Quantity = 0 });

        CollectionAssert.AreEquivalent(new[] { "Description", "Quantity" }, messages.Keys.ToArray());
        StringAssert.Contains(messages["Description"][0], "required");
        StringAssert.Contains(messages["Quantity"][0], "between 1");
    }

    [TestMethod]
    public void Validate_BoardRequest_AppliesTheSharedIdListAndDimensionRules()
    {
        var messages = RequestValidation.Validate(new CreateBoardRequest { Description = "Board", Length = 0, Width = 5, ComponentIds = [Guid.Empty, Guid.Empty] });

        CollectionAssert.AreEquivalent(new[] { "Length", "ComponentIds" }, messages.Keys.ToArray());
    }

    [TestMethod]
    public void Validate_SeveralSubjects_MergesTheirMessagesForTheSameField()
    {
        var messages = RequestValidation.Validate(new Probe { Name = null }, new Probe { Name = null });

        Assert.HasCount(1, messages["Name"]);
    }

    [TestMethod]
    public void Validate_ObjectLevelFailure_IsReportedUnderTheEmptyKey()
    {
        var messages = RequestValidation.Validate(new Whole());

        Assert.AreEqual("The whole is wrong.", messages[string.Empty][0]);
    }

    private sealed class Probe
    {
        [Required(ErrorMessage = "Name is needed.")]
        public string? Name { get; set; }
    }

    private sealed class Whole : IValidatableObject
    {
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
            [new ValidationResult("The whole is wrong.")];
    }
}
