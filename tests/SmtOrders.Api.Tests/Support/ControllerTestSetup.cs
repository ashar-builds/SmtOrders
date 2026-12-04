using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using NSubstitute;

namespace SmtOrders.Api.Tests.Support;

internal static class ControllerTestSetup
{
    public const string LocationUrl = "/api/test/created";

    public static TController Prepare<TController>(TController controller) where TController : ControllerBase
    {
        var factory = Substitute.For<ProblemDetailsFactory>();
        factory.CreateProblemDetails(Arg.Any<HttpContext>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<string?>())
            .Returns(call => new ProblemDetails { Status = call.ArgAt<int?>(1), Title = call.ArgAt<string?>(2) });

        var urlHelper = Substitute.For<IUrlHelper>();
        urlHelper.Action(Arg.Any<UrlActionContext>()).Returns(LocationUrl);

        controller.ProblemDetailsFactory = factory;
        controller.Url = urlHelper;
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        return controller;
    }

    public static int StatusOf(IActionResult? actionResult) =>
        Assert.IsInstanceOfType<IStatusCodeActionResult>(actionResult).StatusCode!.Value;

    public static T ValueOf<T>(IActionResult? actionResult) =>
        Assert.IsInstanceOfType<T>(Assert.IsInstanceOfType<ObjectResult>(actionResult).Value);
}
