using System.Globalization;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// What one field of the map shows, channel by channel. A view fills the channels from the game
/// (<see cref="MapView"/>), the map draws them and knows nothing of the game. A channel that is
/// not set stays empty paper.
/// </summary>
public sealed record FieldChannels(Hexagon Hexagon)
{
    /// <summary>The one number of the field.</summary>
    public FieldNumber? Center { get; init; }

    /// <summary>How much is left of what there was, behind the number in the center. It is wider than a ring.</summary>
    public FieldBar? Bar { get; init; }

    /// <summary>A second number, small below the center.</summary>
    public FootNumber? Foot { get; init; }

    /// <summary>The mix of what the field is about, around its numbers.</summary>
    public FieldRing? Ring { get; init; }

    /// <summary>The colour of a player washed over the field.</summary>
    public Pen? Area { get; init; }

    /// <summary>The outline drawn inside the field.</summary>
    public FieldBorder? Border { get; init; }

    /// <summary>
    /// How much of the field is seen, told by the hatching: the less, the denser. It means the same in
    /// every view and lies over the wash, so the owner of a field is seen beneath it.
    /// </summary>
    public SightLevel Sight { get; init; }
}

/// <summary>
/// A number as it is written on the field, in the pen of its owner. Ink belongs to nobody. The
/// view says how strong it stands and whether a highlighter marks it.
/// </summary>
/// <param name="Leaving">Whether everybody it counts is ordered to leave the field: it is pale.</param>
public readonly record struct FieldNumber(string Text, Pen Pen, NumberWeight Weight = NumberWeight.Strong, Marker? Marker = null, bool Leaving = false)
{
    /// <summary>
    /// An amount of matter short enough for a field: whole below a thousand, then in thousands,
    /// with one decimal below ten thousand. It is cut and never rounded up, so a field never
    /// shows more than it has.
    /// </summary>
    public static string MatterText(int matter)
    {
        if (matter < 1000)
        {
            return matter.ToString(CultureInfo.InvariantCulture);
        }
        if (matter < 10000)
        {
            int tenths = matter / 100;
            return string.Create(CultureInfo.InvariantCulture, $"{tenths / 10}{(tenths % 10 == 0 ? "" : "." + tenths % 10)}k");
        }
        return string.Create(CultureInfo.InvariantCulture, $"{matter / 1000}k");
    }
}

/// <summary>
/// The number at the foot of a field: always small, so it has no weight.
/// </summary>
public readonly record struct FootNumber(string Text, Pen Pen, Marker? Marker = null);

/// <summary>
/// A bar as long as all there was, filled by a highlighter as far as something is left: a share from
/// 0, an empty bar, to 1.
/// </summary>
public readonly record struct FieldBar(Marker Marker, double Share);

/// <summary>
/// How strong the number in the center stands on its field.
/// </summary>
public enum NumberWeight
{
    /// <summary>What the field is about, units for example.</summary>
    Strong,

    /// <summary>What stands back behind the numbers of the players, the matter for example.</summary>
    Quiet
}

/// <summary>
/// A highlighter: across a number, as a highlighter marks a word, it says what the number counts, in a
/// bar how much of it is left. It is never an area, a filled field belongs to a player.
/// </summary>
public enum Marker
{
    /// <summary>Yellow: the field still has matter to harvest.</summary>
    Matter,

    /// <summary>Green: what the player sees there.</summary>
    Vision
}

public static class MarkerExtensions
{
    extension(Marker marker)
    {
        /// <summary>
        /// The class of the stylesheet that fills the stroke of the highlighter.
        /// </summary>
        public string CssClass => marker switch
        {
            Marker.Matter => "marker-matter",
            Marker.Vision => "marker-vision",
            _ => throw new ArgumentOutOfRangeException(nameof(marker), marker, "Unknown marker.")
        };
    }
}

/// <summary>
/// The border of a field: whose it is and how far it is.
/// </summary>
public readonly record struct FieldBorder(Pen Pen, LineKind Kind);
