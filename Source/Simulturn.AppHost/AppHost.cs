var builder = DistributedApplication.CreateBuilder(args);

#pragma warning disable ASPIREBLAZOR001
builder.AddDotnetProject("web", "../Simulturn.Web/Simulturn.Web.csproj")
    .WithExternalHttpEndpoints()
    .ProxyBlazorTelemetry();
#pragma warning restore ASPIREBLAZOR001

builder.Build().Run();
