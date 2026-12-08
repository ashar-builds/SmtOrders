using BlazorBlueprint.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Options;
using SmtOrders.Client;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Auth;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Client.Common.Logging;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

if (builder.HostEnvironment.IsDevelopment())
{
    builder.Logging.AddFilter("SmtOrders", LogLevel.Debug);
}
else
{
    builder.Logging.ClearProviders().AddProvider(new RedactedErrorLoggerProvider(Console.WriteLine, Console.Error.WriteLine));
}

builder.Services.AddApiOptions(builder.Configuration);
builder.Services.AddApiClients();
builder.Services.AddClientAuthentication(builder.Configuration);
builder.Services.AddHandlers();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddBlazorBlueprintComponents();

var host = builder.Build();

await host.Services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken.None);

host.Services.GetRequiredService<ILogger<App>>().Started(builder.HostEnvironment.Environment);

await host.RunAsync();
