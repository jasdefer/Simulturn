using Microsoft.JSInterop;

namespace Simulturn.Web.Client.Table;

/// <summary>
/// The script of a thing on the table, which moves it and plays its sound. The movement is
/// decoration: a thing whose script cannot be loaded or fails works all the same, without it.
/// </summary>
internal sealed class TableScript(IJSInProcessObjectReference? module) : IDisposable
{
    /// <summary>
    /// Loads the script that lies beside the component.
    /// </summary>
    /// <param name="folder">The folder of the component.</param>
    public static async Task<TableScript> Load(IJSRuntime js, string component, string folder = "Table")
    {
        try
        {
            return new TableScript(await js.InvokeAsync<IJSInProcessObjectReference>("import", $"./{folder}/{component}.razor.js"));
        }
        catch (JSException)
        {
            return new TableScript(null);
        }
    }

    /// <summary>
    /// Calls a function of the script and says whether it ran.
    /// </summary>
    public bool Call(string function, params object?[] arguments)
    {
        if (module is null)
        {
            return false;
        }

        try
        {
            module.InvokeVoid(function, arguments);
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }

    public void Dispose() => module?.Dispose();
}
