using System.Text.Json;
using Microsoft.AspNetCore.Components;

namespace Simulturn.Web.Components;

/// <summary>
/// Hands the client what the Aspire AppHost configured for it (<c>ProxyBlazorTelemetry</c>):
/// where the browser sends its telemetry and under which name. Without an AppHost the client
/// gets nothing and sends nothing.
/// </summary>
public static class ClientTelemetry
{
    public static BrowserOptions BrowserOptions(IConfiguration configuration)
    {
        BrowserOptions options = new();
        string? response = configuration["Client:ConfigResponse"];
        if (string.IsNullOrEmpty(response))
        {
            return options;
        }

        using JsonDocument document = JsonDocument.Parse(response);
        if (document.RootElement.TryGetProperty("webAssembly", out JsonElement webAssembly)
            && webAssembly.TryGetProperty("environment", out JsonElement environment))
        {
            foreach (JsonProperty variable in environment.EnumerateObject())
            {
                options.InteractiveWebAssembly.EnvironmentVariables[variable.Name] = variable.Value.GetString() ?? "";
            }
        }
        return options;
    }
}
