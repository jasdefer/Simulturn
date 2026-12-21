using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// What one field of the map shows, channel by channel. A view fills the channels from the game
/// (<see cref="Overview"/>), the map draws them and knows nothing of the game. A channel that is
/// not set stays empty paper.
/// </summary>
public sealed record FieldChannels(Hexagon Hexagon)
{
    /// <summary>The one number of the field.</summary>
    public FieldNumber? Center { get; init; }

    /// <summary>Whose colour fills the field.</summary>
    public Pen? Area { get; init; }

    /// <summary>The outline drawn inside the field.</summary>
    public FieldBorder? Border { get; init; }
}

/// <summary>
/// A number as it is written on the field, in the pen of its owner. Ink belongs to nobody.
/// </summary>
public readonly record struct FieldNumber(string Text, Pen Pen);

/// <summary>
/// The border of a field: whose it is and how far it is.
/// </summary>
public readonly record struct FieldBorder(Pen Pen, LineKind Kind);
