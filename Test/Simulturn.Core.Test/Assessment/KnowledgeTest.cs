using System.Collections.Frozen;
using System.Collections.Immutable;
using Simulturn.Core.Assessment;
using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Report;
using Simulturn.Core.Model.State;
using Simulturn.Core.Play;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Core.Test.Assessment;

public sealed class KnowledgeTest
{
    private const string Player = "Player01";
    private const string Opponent = "Player02";
    private const string Third = "Player03";
    private static readonly Hexagon _start = new(-3, 0);
    private static readonly Hexagon _guarded = new(-2, 0);
    private static readonly Hexagon _opponentStart = new(3, 0);

    /// <summary>
    /// A line of 7 hexagons with 1000 matter each. The player starts on one end next to a neutral
    /// guard of 3 dots, the opponent on the other end, out of sight, with 5 dots and a plane.
    /// </summary>
    private static readonly GameSettings _settings = TestSettings.Create(Maps.Line(-3, 3, matter: 1000)
        .SetItem(_start, Maps.Start(Player))
        .SetItem(_guarded, Maps.Hexagon(1000) with { NeutralArmy = new Army() { Dot = 3 } })
        .SetItem(_opponentStart, Maps.Start(Opponent)));

    private static PlayerGameState StartView(GameSettings settings)
    {
        return FogOfWar.GetPlayerGameState(Game.Start(settings).State, Player);
    }

    private static FightReport Fight(params (string Player, Army Army, Army Losses, ImmutableDictionary<Upgrade, byte> Upgrades)[] sides)
    {
        return new FightReport()
        {
            Armies = sides.ToImmutableDictionary(x => x.Player, x => x.Army),
            Losses = sides.ToImmutableDictionary(x => x.Player, x => x.Losses),
            UpgradeLevels = sides.ToImmutableDictionary(x => x.Player, x => x.Upgrades)
        };
    }

    private static readonly ImmutableDictionary<Upgrade, byte> _none = ImmutableDictionary<Upgrade, byte>.Empty;

    [Test]
    public void HexagonInSight_IsKnownAsSeenInTheTurn()
    {
        Knowledge knowledge = Knowledge.After(null, StartView(_settings));

        knowledge.Units(_guarded).ShouldBe(new Known<ImmutableDictionary<string, int>>(knowledge.Units(_guarded).Value, 0));
        knowledge.Units(_guarded).Value.ShouldBe(new Dictionary<string, int>() { { Neutral.Id, 3 } });
        knowledge.Matter(_guarded).ShouldBe(new Known<int>(1000, 0));
        knowledge.LastSeen(_guarded).ShouldBe((ushort)0);
    }

    [Test]
    public void HexagonNeverSeen_IsKnownAsTheMapStartedWithAndWithoutATurn()
    {
        Knowledge knowledge = Knowledge.After(null, StartView(_settings));

        knowledge.Buildings(_opponentStart).SeenIn.ShouldBeNull();
        knowledge.Buildings(_opponentStart).Value.ShouldBe(new Dictionary<string, Compound>() { { Opponent, Maps.StartCompound } });
        knowledge.Units(_opponentStart).Value.ShouldBe(new Dictionary<string, int>() { { Opponent, Maps.StartArmy.Total } });
        knowledge.Matter(_opponentStart).ShouldBe(new Known<int>(1000, null));
        knowledge.LastSeen(_opponentStart).ShouldBeNull();
    }

    [Test]
    public void SurvivorsOf_KeepsEveryOpponentApartWithoutDotsAndWithoutNeutralArmies()
    {
        PlayerTurnReport report = new()
        {
            Fights = ImmutableDictionary<Hexagon, FightReport>.Empty
                .Add(new Hexagon(0, 0), Fight(
                    (Player, new Army() { Square = 5 }, new Army() { Square = 5 }, _none),
                    (Opponent, new Army() { Circle = 6, Dot = 2 }, new Army() { Circle = 1, Dot = 2 }, _none),
                    (Third, new Army() { Triangle = 4 }, new Army() { Triangle = 1 }, _none)))
                .Add(new Hexagon(1, 0), Fight(
                    (Player, new Army() { Square = 2 }, Army.Empty, _none),
                    (Neutral.Id, new Army() { Dot = 3 }, new Army() { Dot = 3 }, _none)))
        };

        Knowledge.SurvivorsOf(report, Player).ShouldBe(new Dictionary<string, Army>()
        {
            { Opponent, new Army() { Circle = 5 } },
            { Third, new Army() { Triangle = 3 } }
        }, ignoreOrder: true);
        Knowledge.SurvivorsOf(PlayerTurnReport.Empty, Player).ShouldBeEmpty();
    }

    [Test]
    public void After_KeepsTheLastSurvivorsOfAnOpponentThatDidNotFightAgain()
    {
        PlayerGameState view = StartView(_settings);
        PlayerTurnReport fought = new()
        {
            Fights = ImmutableDictionary<Hexagon, FightReport>.Empty.Add(_guarded, Fight(
                (Player, new Army() { Square = 5 }, new Army() { Square = 2 }, _none),
                (Opponent, new Army() { Circle = 6 }, new Army() { Circle = 2 }, _none)))
        };

        Knowledge knowledge = Knowledge.After(Knowledge.After(null, view with { Report = fought }), view with { Turn = 1 });

        knowledge.LastSurvivors.ShouldBe(new Dictionary<string, Army>() { { Opponent, new Army() { Circle = 4 } } });
    }

    [Test]
    public void UpgradesOf_AreTheStartUpgradesAndTheHighestLevelsAFightLaidOpen()
    {
        GameSettings settings = _settings with
        {
            StartUpgrades = new Dictionary<string, ImmutableArray<Upgrade>>() { { Opponent, [Upgrade.StartMatter] } }.ToFrozenDictionary()
        };
        PlayerGameState view = StartView(settings);
        PlayerTurnReport fought = new()
        {
            Fights = ImmutableDictionary<Hexagon, FightReport>.Empty.Add(_guarded, Fight(
                (Player, new Army() { Square = 5 }, Army.Empty, _none),
                (Opponent, new Army() { Circle = 6 }, new Army() { Circle = 6 }, _none.Add(Upgrade.CircleExponent, 2))))
        };

        Knowledge knowledge = Knowledge.After(Knowledge.After(null, view with { Report = fought }), view with { Turn = 1 });

        knowledge.UpgradesOf(Opponent).ShouldBe(new Dictionary<Upgrade, byte>() { { Upgrade.StartMatter, 1 }, { Upgrade.CircleExponent, 2 } }, ignoreOrder: true);
        knowledge.UpgradesOf(Third).ShouldBeEmpty();
    }
}
