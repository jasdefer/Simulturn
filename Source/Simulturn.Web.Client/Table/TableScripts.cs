using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Simulturn.Web.Client.Table;

/// <summary>
/// Loads the scripts of the things on the table. What fails, on loading or on a later call, is
/// logged as a warning and stops nothing.
/// </summary>
internal sealed class TableScripts(IJSRuntime js, ILogger<TableScript> log)
{
    /// <summary>
    /// Loads the script that lies beside the component.
    /// </summary>
    /// <param name="folder">The folder of the component.</param>
    public Task<TableScript> Load(string component, string folder = "Table") => Import($"./{folder}/{component}.razor.js");

    /// <summary>
    /// Loads a script of <c>wwwroot</c> that belongs to no component.
    /// </summary>
    public Task<TableScript> LoadShared(string name) => Import($"./{name}.js");

    private async Task<TableScript> Import(string path)
    {
        try
        {
            return new TableScript(path, await js.InvokeAsync<IJSInProcessObjectReference>("import", path), log);
        }
        catch (JSException exception)
        {
            log.LogWarning(exception, "The script {Script} could not be loaded", path);
            return new TableScript(path, null, log);
        }
    }
}
