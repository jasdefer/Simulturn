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

    /// <summary>What fills the field: the colour of a player or a highlighter.</summary>
    public FieldArea? Area { get; init; }

    /// <summary>The outline drawn inside the field.</summary>
    public FieldBorder? Border { get; init; }
}

/// <summary>
/// A number as it is written on the field, in the pen of its owner. Ink belongs to nobody.
/// </summary>
public readonly record struct FieldNumber(string Text, Pen Pen);

/// <summary>
/// The fill of a field: a field holds one area, so a view decides which of them it shows.
/// </summary>
public union FieldArea(Wash, MatterMarker)
{
    public override string ToString() => Value?.ToString() ?? nameof(FieldArea);
}

/// <summary>
/// The colour of a player washed over the field.
/// </summary>
public sealed record Wash(Pen Pen);

/// <summary>
/// The yellow highlighter of matter: the field still has matter to harvest.
/// </summary>
public sealed record MatterMarker;

/// <summary>
/// The border of a field: whose it is and how far it is.
/// </summary>
public readonly record struct FieldBorder(Pen Pen, LineKind Kind);
