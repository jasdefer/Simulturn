using Microsoft.AspNetCore.Components;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Web.Client.Table;

namespace Simulturn.Web.Client.Slips;

/// <summary>
/// The pen that draws an order and the rubber that takes it back, on everything of a page that shows
/// it (<c>drawn-order.js</c>). The page changes at once and the pen follows: whoever enters orders
/// tells it <see cref="Changes"/> before the page draws them, and <see cref="Follow"/> after every
/// rendering.
/// </summary>
internal sealed class OrderPen : IDisposable
{
    private readonly TableScript _script;
    private readonly ElementReference _page;
    private OrderChanges? _changes;

    private OrderPen(TableScript script, ElementReference page)
    {
        _script = script;
        _page = page;
    }

    /// <param name="page">What the orders are shown on. It has to be drawn already.</param>
    public static async Task<OrderPen> Load(TableScripts scripts, ElementReference page)
    {
        return new OrderPen(await scripts.LoadShared("drawn-order"), page);
    }

    /// <summary>
    /// The orders of a field are about to change: keeps in sight what is there now.
    /// </summary>
    public void Changes(Hexagon hexagon, IReadOnlyDictionary<Hexagon, Command> before, IReadOnlyDictionary<Hexagon, Command> after)
    {
        _script.Call("keep", _page);
        _changes = OrderChanges.On(hexagon, before, after);
    }

    /// <summary>
    /// The page is drawn: draws or rubs out what has changed on it, if something has.
    /// </summary>
    public void Follow()
    {
        if (_changes is not { } changes)
        {
            return;
        }

        _changes = null;
        // The names are the ones the script reads.
        var drawn = changes.Drawn.Select(order => new { name = order.Name, strokes = order.Strokes.Paths.ToArray(), time = order.Strokes.Milliseconds, heavy = order.Strokes.Heavy });
        _script.Call("follow", _page, drawn.ToArray(), changes.Rubbed.ToArray());
    }

    /// <summary>
    /// The page is about to show something else: ends whatever is still being drawn or rubbed out.
    /// </summary>
    public void Settle() => _script.Call("settle", _page);

    public void Dispose() => _script.Dispose();
}
