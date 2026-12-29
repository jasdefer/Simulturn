namespace Simulturn.Web.Client.Drawing;

/// <summary>
/// How far something is, told by its line. The same three lines draw a border, a ring and an arrow.
/// </summary>
public enum LineKind
{
    /// <summary>It is there.</summary>
    Solid,

    /// <summary>It is on its way: a training, a construction.</summary>
    Dashed,

    /// <summary>An order of the turn that is shown. It can still change only while that turn is open.</summary>
    Pencil
}
