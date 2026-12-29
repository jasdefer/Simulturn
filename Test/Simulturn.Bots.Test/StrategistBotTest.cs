using Simulturn.Bots.Catalog;
using Simulturn.Bots.Catalog.Rules;
using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Bots.Test;

public sealed class StrategistBotTest
{
    private const string Player = BotGame.Player;
    private const string Opponent = BotGame.Opponent;

    [Test]
    [Arguments(MapType.HomeOnly)]
    [Arguments(MapType.Expansions)]
    [Arguments(MapType.Guarded)]
    public void LearnedStrategy_FitsTheKindOfMap(MapType map)
    {
        Strategy expected = map switch
        {
            MapType.HomeOnly => LearnedStrategies.HomeOnly,
            MapType.Expansions => LearnedStrategies.FreeFields,
            MapType.Guarded => LearnedStrategies.Guarded,
            _ => throw new ArgumentOutOfRangeException(nameof(map), map, null)
        };

        LearnedStrategies.For(DefaultSettings.Create(MapGeneratorOptions.Of(map))).ShouldBeSameAs(expected);
    }

    [Test]
    public void WithoutAHorizon_PlaysTheStrategyAlone()
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.HomeOnly);
        Strategy strategy = new() { EarlyTrainingBuildings = 2 };

        BotGame game = BotGame.Play(settings, new StrategistBot(new StrategistBotOptions() { Horizon = 0, Strategy = strategy }), turns: 1);

        game.Commands[0].ShouldBe(Steward.Orders(game.States[0], Player, strategy), ignoreOrder: true);
    }

    [Test]
    public void ArmyThatWinsClearly_RazesTheOpponent()
    {
        GameSettings settings = LineGame.Create(new Army() { Square = 12, Dot = 5 }, new Army() { Dot = 5 }, matter: 0);

        var (states, _) = BotGame.Play(settings, new StrategistBot(), turns: 12);

        states[^1].PlayerStates[Opponent].Compounds.Values.ShouldAllBe(x => x.IsEmpty);
    }

    [Test]
    [MethodDataSource(typeof(MatchCases), nameof(MatchCases.MapTypes))]
    public void MatchAgainstAnOpponentThatDoesNothing_IsWon(MapType map)
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Of(map) with { Seed = 2 });

        BotGame game = BotGame.Play(settings, new StrategistBot(new StrategistBotOptions() { Horizon = 4 }), turns: 100);

        game.States[^1].PlayerStates[Opponent].Compounds.Values.ShouldAllBe(x => x.IsEmpty);
    }

    [Test]
    [Arguments(3)]
    [Arguments(6)]
    public void MatchWithMorePlayers_IsPlayedWithValidCommands(int players)
    {
        // The match throws on the first invalid command.
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Expansions with { PlayerIds = Maps.PlayerIds(players) });
        Dictionary<string, IBot> bots = settings.PlayerIds.ToDictionary(x => x, IBot (_) => new StrategistBot(new StrategistBotOptions() { Horizon = 3 }));

        MatchResult result = Match.Play(settings, bots, new MatchLimits() { MaxTurns = 30 });

        result.Turns.ShouldBe((ushort)30);
    }

    [Test]
    public void SameSettings_PlayTheSameMatch()
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Guarded);
        MatchLimits limits = new() { MaxTurns = 40 };
        List<string> Played()
        {
            List<string> states = [];
            Match.Play(settings, new Dictionary<string, IBot>() { { Player, new StrategistBot() }, { Opponent, new RuleBot(1) } }, limits, x => states.Add(GameStateSnapshot.Of(x.State)));
            return states;
        }

        Played().ShouldBe(Played());
    }
}
