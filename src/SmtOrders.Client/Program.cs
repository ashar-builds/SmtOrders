using BlazorBlueprint.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SmtOrders.Client;
using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddApiOptions(builder.Configuration);
builder.Services.AddApiClients();
builder.Services.AddHandlers();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddBlazorBlueprintComponents();

var host = builder.Build();

await host.Services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(CancellationToken.None);

await host.RunAsync();
