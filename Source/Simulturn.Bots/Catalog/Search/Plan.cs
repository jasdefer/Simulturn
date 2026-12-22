using System.Text;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Fighting units on their way: the units that stand on the position go to the target, after
/// waiting the delay in turns. They enter a hexagon with units of somebody else only if they win
/// the fight there, and wait in front of it otherwise.
/// </summary>
/// <param name="Raze">Whether the units go on to the nearest buildings of an opponent once none are left at the target. Without it the march ends at the target.</param>
internal readonly record struct March(Hexagon Position, Hexagon Target, int Delay, bool Raze);

/// <summary>
/// A dot on its way to a hexagon it claims with a plane.
/// </summary>
internal readonly record struct Trek(Hexagon Position, Hexagon Target);

/// <summary>
/// What the matter of a player goes to first.
/// </summary>
internal enum Effort
{
    /// <summary>
    /// Harvesters and planes first, fighting units with what is left.
    /// </summary>
    Both,

    /// <summary>
    /// Fighting units first, harvesters and planes with what is left.
    /// </summary>
    Army
}

/// <summary>
/// What a player is up to for the next turns, as far as the <see cref="SearchBot"/> tells plans
/// apart: the <see cref="Script"/> turns it into the commands of every turn. The search compares
/// plans by playing them out, so a plan holds only what is worth a comparison.
/// </summary>
internal sealed record Plan
{
    /// <summary>
    /// The weights of the fighting types the player trains and builds training buildings for.
    /// The value for dots is not read.
    /// </summary>
    public Army Mix { get; init; } = new() { Triangle = 1, Circle = 1, Square = 1 };

    /// <summary>
    /// Whether the player also trains in every training building it has, whatever the mix. It
    /// is what the bot assumes of an opponent: the buildings it sees tell what is trained.
    /// </summary>
    public bool EveryBuilding { get; init; }

    public Effort Effort { get; init; } = Effort.Both;

    /// <summary>
    /// Whether the player builds a training building of every fighting type, also of the types
    /// it does not train: an opponent then cannot tell from the buildings what is trained.
    /// </summary>
    public bool Decoy { get; init; }

    /// <summary>
    /// Whether dots leave to claim free hexagons with matter.
    /// </summary>
    public bool Expand { get; init; } = true;

    /// <summary>
    /// The upgrade the player researches where it can, or null.
    /// </summary>
    public Upgrade? Research { get; init; }

    /// <summary>
    /// The hexagon the fighting units gather on that are on no march, or null if they stay where
    /// they were trained.
    /// </summary>
    public Hexagon? Rally { get; init; }

    public ImmutableArray<March> Marches { get; init; } = [];

    /// <summary>
    /// The hexagon a dot watches the opponent from, and where that dot is now. Null if the
    /// player sends none.
    /// </summary>
    public Hexagon? ScoutPost { get; init; }

    public Hexagon? Scout { get; init; }

    /// <summary>
    /// The pioneers on their way. The search does not decide on them: the script sends them.
    /// </summary>
    public ImmutableArray<Trek> Treks { get; init; } = [];

    /// <summary>
    /// The march of the units on the hexagon, or null if they stay.
    /// </summary>
    public March? MarchFrom(Hexagon position)
    {
        foreach (March march in Marches)
        {
            if (march.Position == position)
            {
                return march;
            }
        }
        return null;
    }

    /// <summary>
    /// The plan with the units on the hexagon sent on the march, or left where they are without one.
    /// </summary>
    public Plan WithMarch(Hexagon position, March? march)
    {
        ImmutableArray<March> others = [.. Marches.Where(x => x.Position != position)];
        return this with { Marches = march is { } added ? others.Add(added) : others };
    }

    /// <summary>
    /// A text that is the same for plans the search takes for the same, whatever the order of
    /// their marches. The scout is not part of it: the search does not decide on it.
    /// </summary>
    public string Key()
    {
        StringBuilder key = new();
        key.Append(Mix.Triangle).Append(',').Append(Mix.Circle).Append(',').Append(Mix.Square)
            .Append(EveryBuilding ? 'B' : 'b')
            .Append(Expand ? 'E' : 'e')
            .Append((int)Effort)
            .Append(Decoy ? 'D' : 'd')
            .Append('r').Append(Research is { } upgrade ? (int)upgrade : -1);
        if (Rally is { } rally)
        {
            key.Append('@').Append(rally.X).Append(',').Append(rally.Y);
        }
        foreach (March march in Marches.OrderBy(x => x.Position))
        {
            key.Append('|').Append(march.Position.X).Append(',').Append(march.Position.Y)
                .Append('>').Append(march.Target.X).Append(',').Append(march.Target.Y)
                .Append('+').Append(march.Delay).Append(march.Raze ? 'R' : 'r');
        }
        return key.ToString();
    }
}
