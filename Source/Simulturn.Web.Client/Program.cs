using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Simulturn.Web.Client.Table;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.AddBlazorClientServiceDefaults();
builder.Services.AddScoped<TableScripts>();

await builder.Build().RunAsync();
