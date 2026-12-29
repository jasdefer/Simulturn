using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Simulturn.Web.Client.Table;

/// <summary>
/// The script of a thing on the table, which moves it and plays its sound (<see cref="TableScripts"/>
/// loads it). The movement is decoration: a thing whose script cannot be loaded or fails works all
/// the same, without it, and the log tells what failed. Only the table of a player loses more: its
/// script keeps the focus on the table and gives it the space bar.
/// </summary>
internal sealed class TableScript(string path, IJSInProcessObjectReference? module, ILogger<TableScript> log) : IDisposable
{
    /// <summary>
    /// Calls a function of the script and says whether it ran. What goes wrong only after the call,
    /// in a movement or a sound that is still going on, is not noticed here.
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
        catch (JSException exception)
        {
            log.LogWarning(exception, "{Function} of the script {Script} failed", function, path);
            return false;
        }
    }

    public void Dispose() => module?.Dispose();
}
