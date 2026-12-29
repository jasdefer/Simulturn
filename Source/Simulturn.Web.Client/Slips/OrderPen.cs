using Microsoft.AspNetCore.Components;
using Simulturn.Web.Client.Signs;
using Simulturn.Web.Client.Table;

namespace Simulturn.Web.Client.Slips;

/// <summary>
/// The pen that draws an order and the rubber that takes it back, on everything of a page that shows
/// it (<c>drawn-order.js</c>). The page changes at once and the pen follows: whoever enters orders
/// tells it <see cref="Changes"/> or <see cref="MovesChange"/> while the old state is still drawn, and
/// <see cref="Follow"/> after every rendering.
/// </summary>
internal sealed class OrderPen : IDisposable
{
    // How long a stroke of an arrow takes: its line and the two of its head.
    private const int ArrowMilliseconds = 90;

    private readonly TableScript _script;
    private readonly ElementReference _page;
    private (Orderable What, bool TakenBack)? _changed;
    private bool _moved;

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
    /// One is about to be ordered or taken back: keeps in sight what that changes.
    /// </summary>
    public void Changes(Orderable what, bool takenBack)
    {
        _script.Call("keep", _page, what.ToString());
        _changed = (what, takenBack);
    }

    /// <summary>
    /// Who goes where is about to change: keeps the arrows in sight. Which of them are new, gone or carry
    /// another number is seen on the page afterwards.
    /// </summary>
    public void MovesChange()
    {
        _script.Call("keepMoves", _page);
        _moved = true;
    }

    /// <summary>
    /// The page is drawn: draws or rubs out what has changed on it, if something has.
    /// </summary>
    public void Follow()
    {
        if (_moved)
        {
            _moved = false;
            _script.Call("moveUnits", _page, ArrowMilliseconds);
        }
        if (_changed is not { } changed)
        {
            return;
        }

        _changed = null;
        if (changed.TakenBack)
        {
            _script.Call("rub", _page, changed.What.ToString());
        }
        else
        {
            SignStrokes strokes = changed.What.Strokes;
            _script.Call("draw", _page, changed.What.ToString(), strokes.Paths.ToArray(), strokes.Milliseconds, strokes.Heavy);
        }
    }

    /// <summary>
    /// The page is about to show something else: ends whatever is still being drawn or rubbed out.
    /// </summary>
    public void Settle() => _script.Call("settle", _page);

    public void Dispose() => _script.Dispose();
}
