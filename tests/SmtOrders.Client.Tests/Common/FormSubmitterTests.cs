using Microsoft.AspNetCore.Components.Forms;
using SmtOrders.Client.Common.Forms;
using SmtOrders.Client.Common.Results;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Features.Orders;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Tests.Common;

[TestClass]
public sealed class FormSubmitterTests
{
    private static readonly Task<Result<IdResponse>> Saved = Task.FromResult<Result<IdResponse>>(new IdResponse(Guid.CreateVersion7()));

    [TestMethod]
    public async Task Submit_ValidRequest_SendsAndReturnsNoProblem()
    {
        var model = new ComponentFormModel { Description = "Resistor", Quantity = 5 };
        var context = new EditContext(model);
        var sent = 0;

        var problem = await new FormSubmitter(context).SubmitAsync(model, model.ToCreateRequest(), () =>
        {
            sent++;
            return Saved;
        });

        Assert.IsNull(problem);
        Assert.AreEqual(1, sent);
        Assert.IsFalse(context.GetValidationMessages().Any());
    }

    [TestMethod]
    public async Task Submit_InvalidRequest_ShowsTheMessagesAndDoesNotSend()
    {
        var model = new ComponentFormModel { Description = " ", Quantity = 0 };
        var context = new EditContext(model);
        var changes = 0;
        context.OnValidationStateChanged += (_, _) => changes++;
        var sent = 0;

        var problem = await new FormSubmitter(context).SubmitAsync(model, model.ToCreateRequest(), () =>
        {
            sent++;
            return Saved;
        });

        var error = Assert.IsInstanceOfType<FieldValidationError>(problem);
        CollectionAssert.AreEquivalent(new[] { "Description", "Quantity" }, error.Errors.Keys.ToArray());
        Assert.AreEqual(0, sent);
        Assert.IsTrue(context.GetValidationMessages(context.Field("Description")).Any());
        Assert.IsTrue(context.GetValidationMessages(context.Field("Quantity")).Any());
        Assert.AreEqual(1, changes);
    }

    [TestMethod]
    public async Task Submit_ModelLevelRule_IsShownOnTheField()
    {
        var model = new OrderFormModel { Description = "Batch", OrderDate = null, BoardIds = [Guid.CreateVersion7()] };
        var context = new EditContext(model);

        var problem = await new FormSubmitter(context).SubmitAsync(model, model.ToCreateRequest(), () => Saved);

        Assert.IsInstanceOfType<FieldValidationError>(problem);
        CollectionAssert.AreEqual(new[] { "Choose the order date and time." }, context.GetValidationMessages(context.Field("OrderDate")).ToArray());
    }

    [TestMethod]
    public async Task Submit_WhenTheApiRejectsAField_ShowsItAndReturnsTheError()
    {
        var model = new ComponentFormModel { Description = "Resistor", Quantity = 5 };
        var context = new EditContext(model);
        var rejected = new FieldValidationError("Invalid.", new Dictionary<string, string[]> { ["Description"] = ["Already taken."] });

        var problem = await new FormSubmitter(context).SubmitAsync(model, model.ToCreateRequest(), () => Task.FromResult<Result<IdResponse>>(rejected));

        Assert.AreSame(rejected, problem);
        CollectionAssert.AreEqual(new[] { "Already taken." }, context.GetValidationMessages(context.Field("Description")).ToArray());
    }

    [TestMethod]
    public async Task Submit_WhenTheApiReturnsAnotherProblem_ReturnsItWithoutFieldMessages()
    {
        var model = new ComponentFormModel { Description = "Resistor", Quantity = 5 };
        var context = new EditContext(model);
        var conflict = new ConflictError("Conflict.", ["Because."]);

        var problem = await new FormSubmitter(context).SubmitAsync(model, model.ToCreateRequest(), () => Task.FromResult<Result<IdResponse>>(conflict));

        Assert.AreSame(conflict, problem);
        Assert.IsFalse(context.GetValidationMessages().Any());
    }

    [TestMethod]
    public async Task Submit_Again_ClearsThePreviousMessages()
    {
        var model = new ComponentFormModel { Description = " ", Quantity = 0 };
        var context = new EditContext(model);
        var submitter = new FormSubmitter(context);
        await submitter.SubmitAsync(model, model.ToCreateRequest(), () => Saved);

        model.Description = "Resistor";
        model.Quantity = 5;
        var problem = await submitter.SubmitAsync(model, model.ToCreateRequest(), () => Saved);

        Assert.IsNull(problem);
        Assert.IsFalse(context.GetValidationMessages().Any());
    }
}
