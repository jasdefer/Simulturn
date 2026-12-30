using Simulturn.Core.Assessment;

namespace Simulturn.Web.Client.Sheets;

/// <summary>
/// How current something a sheet shows is: in sight on this sheet, seen on an earlier one, or
/// never seen and known from the start of the map alone.
/// </summary>
public union Sight(InSight, SeenBefore, NeverSeen)
{
    /// <summary>
    /// The sight of a known value on the sheet of the turn.
    /// </summary>
    public static Sight Of<T>(Known<T> known, ushort turn)
    {
        return known.SeenIn switch
        {
            null => new NeverSeen(),
            ushort seenIn when seenIn == turn => new InSight(),
            ushort seenIn => new SeenBefore(seenIn)
        };
    }

    public override string ToString() => Value?.ToString() ?? nameof(Sight);
}

/// <summary>
/// Seen on this sheet.
/// </summary>
public sealed record InSight;

/// <summary>
/// Out of sight now and last seen on the sheet of an earlier turn.
/// </summary>
public sealed record SeenBefore(int Turn);

/// <summary>
/// Never seen: what the map started with.
/// </summary>
public sealed record NeverSeen;

/// <summary>
/// How much is seen of a field, from everything to nothing ever.
/// </summary>
public enum SightLevel
{
    /// <summary>Everything on the field is seen now.</summary>
    Full,

    /// <summary>The matter and the buildings are seen now, the units are not.</summary>
    Half,

    /// <summary>Nothing is seen now, but something was on an earlier sheet.</summary>
    Before,

    /// <summary>Nothing was ever seen: the field is known from the start of the map alone.</summary>
    Never
}
