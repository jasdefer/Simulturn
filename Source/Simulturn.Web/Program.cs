using Simulturn.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

IConfigurationSection proxy = builder.Configuration.GetSection("ReverseProxy");
if (proxy.Exists())
{
    builder.Services.AddReverseProxy()
        .LoadFromConfig(proxy)
        .AddServiceDiscoveryDestinationResolver();
}

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapDefaultEndpoints();
if (proxy.Exists())
{
    app.MapReverseProxy();
}
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Simulturn.Web.Client._Imports).Assembly);

app.Run();
