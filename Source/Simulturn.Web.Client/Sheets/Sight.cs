using Simulturn.Core.Assessment;

namespace Simulturn.Web.Client.Sheets;

/// <summary>
/// How current something a sheet shows is: in sight on this sheet, seen on an earlier one, or
/// never seen and known from the start of the map alone.
/// </summary>
public union Sight(InSight, SeenBefore, NeverSeen)
{
    /// <summary>
    /// How many turns old the knowledge is, zero for what is in sight. The map is known since the
    /// start, so what was never seen is as old as the game.
    /// </summary>
    public int Age => this switch
    {
        InSight => 0,
        SeenBefore before => before.Age,
        NeverSeen never => never.Age
    };

    /// <summary>
    /// The sight of a known value on the sheet of the turn.
    /// </summary>
    public static Sight Of<T>(Known<T> known, ushort turn)
    {
        return known.SeenIn switch
        {
            null => new NeverSeen(turn),
            ushort seenIn when seenIn == turn => new InSight(),
            ushort seenIn => new SeenBefore(seenIn, turn - seenIn)
        };
    }

    public override string ToString() => Value?.ToString() ?? nameof(Sight);
}

/// <summary>
/// Seen on this sheet.
/// </summary>
public sealed record InSight;

/// <summary>
/// Out of sight now and last seen on an earlier sheet.
/// </summary>
public sealed record SeenBefore(int Turn, int Age);

/// <summary>
/// Never seen: what the map started with. On the first sheet the age is zero, so it is still current.
/// </summary>
public sealed record NeverSeen(int Age);
