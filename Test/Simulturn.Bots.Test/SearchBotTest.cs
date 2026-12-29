using Simulturn.Bots.Catalog;
using Simulturn.Bots.Catalog.Rules;
using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Bots.Test;

public sealed class SearchBotTest
{
    private const string Player = BotGame.Player;
    private const string Opponent = BotGame.Opponent;

    [Test]
    public void ArmyThatWinsClearly_RazesTheOpponent()
    {
        GameSettings settings = LineGame.Create(new Army() { Square = 12, Dot = 5 }, new Army() { Dot = 5 }, matter: 0);

        var (states, _) = BotGame.Play(settings, new SearchBot(), turns: 12);

        states[^1].PlayerStates[Opponent].Compounds.Values.ShouldAllBe(x => x.IsEmpty);
    }

    [Test]
    public void MatchAgainstAnOpponentThatDoesNothing_IsWonAlthoughDotsAreImaginedThatDoNotExist()
    {
        // The bot expects the opponent to train dots, and here it once chased them for the whole game.
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Expansions with { Seed = 2 });
        ImmutableArray<string> seats = settings.PlayerIds;

        MatchResult result = Match.Play(
            settings,
            new Dictionary<string, IBot>() { { seats[0], new SearchBot() }, { seats[1], new IdleBot() } },
            new MatchLimits() { MaxTurns = 100 });

        result.WinnerId.ShouldBe(seats[0]);
    }

    [Test]
    public void SameSettings_PlayTheSameMatch()
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Expansions);
        MatchLimits limits = new() { MaxTurns = 40 };
        List<string> Played()
        {
            List<string> states = [];
            Match.Play(settings, new Dictionary<string, IBot>() { { Player, new SearchBot() }, { Opponent, new RuleBot(1) } }, limits, x => states.Add(GameStateSnapshot.Of(x.State)));
            return states;
        }

        Played().ShouldBe(Played());
    }
}
