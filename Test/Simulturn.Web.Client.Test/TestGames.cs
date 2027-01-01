using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;

namespace Simulturn.Web.Client.Test;

/// <summary>
/// The start of a game and what happens in it, for whoever builds its turns by hand.
/// </summary>
internal static class TestGames
{
    public const string You = "Player01";
    public const string Opponent = "Player02";

    /// <summary>Where you start in <see cref="FarApart"/>.</summary>
    public static Hexagon Home { get; } = new(0, 0);

    /// <summary>
    /// The start of two players at the ends of a line, too far apart to see each other. Every field between them has matter.
    /// </summary>
    public static GameState FarApart { get; } = new(DefaultSettings.Create(Maps.Line(0, 10, matter: 1000)
        .SetItem(Home, Maps.Start(You))
        .SetItem(new Hexagon(10, 0), Maps.Start(Opponent))));

    /// <summary>
    /// A turn in which nothing happened but a fight, in which every side had one unit and lost it.
    /// </summary>
    public static TurnReport Fight(Hexagon hexagon, params string[] sides)
    {
        ImmutableDictionary<string, Army> armies = sides.ToImmutableDictionary(side => side, _ => new Army() { Square = 1 });
        return TurnReport.Empty with
        {
            Fights = TurnReport.Empty.Fights.Add(hexagon, new FightReport()
            {
                Armies = armies,
                Losses = armies,
                UpgradeLevels = sides.ToImmutableDictionary(side => side, _ => ImmutableDictionary<Upgrade, byte>.Empty)
            })
        };
    }
}
