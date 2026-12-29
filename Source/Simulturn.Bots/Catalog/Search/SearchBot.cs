using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Chooses what it does by playing it ahead with the engine. It keeps a full state it believes in
/// (<see cref="Belief"/>), lets a <see cref="Steward"/> play every candidate from there for both
/// sides (<see cref="Rollout"/>), and orders the first turn of the best one.
/// <para>
/// The opponent in the rollout is a guess, so a small advantage in it means nothing. The bot
/// therefore leaves its default strategy only for a clear advantage that is no disadvantage in
/// any of its scenarios, and decides anew every turn. It rolls no dice.
/// </para>
/// </summary>
public sealed class SearchBot : IBot
{
    /// <summary>
    /// The advantage, on the scale of <see cref="Rollout"/>, for which the bot leaves its plan.
    /// </summary>
    private const double Margin = 0.03;

    /// <summary>
    /// The candidates that are played in every scenario, after all of them were played in the first.
    /// </summary>
    private const int Finalists = 6;

    /// <summary>
    /// The strength the main army needs on a hexagon it is sent to by the search alone.
    /// </summary>
    private const double MarchStrength = 1.5;

    /// <summary>
    /// What all strategies of the bot have in common. It is a measure for other bots and so keeps
    /// playing as it was measured, without what the steward has learned since.
    /// </summary>
    private static readonly Strategy _basis = new() { SecuresDots = false, Detours = false, ForwardFirst = false };

    /// <summary>
    /// What the bot does unless something else is clearly better.
    /// </summary>
    private static readonly Strategy _default = _basis with { Fields = 2 };

    /// <summary>
    /// What the opponents are assumed to have done since the turn before.
    /// </summary>
    private static readonly Strategy _assumed = _basis with { Fields = 3, Spread = true, Research = false };

    private static readonly Strategy _steadyReply = _basis with { Fields = 2 };
    private static readonly Strategy _aggressiveReply = _basis with { Fields = 2, AttackRatio = 1.0, EarlyTrainingBuildings = 1 };

    private static readonly ImmutableArray<Strategy> _alternatives =
    [
        .. from fields in (int[])[1, 2, 3]
           from ratio in (double[])[0.9, 1.3, 2, double.PositiveInfinity]
           select _basis with { Fields = fields, AttackRatio = ratio },
        _basis with { Fields = 1, EarlyTrainingBuildings = 2, DotLimit = 9, AttackRatio = 1.1 },
        _basis with { Fields = 2, EarlyTrainingBuildings = 1 }
    ];

    private readonly SearchBotOptions _options;
    private readonly Dictionary<Hexagon, int> _lostLookouts = [];
    private Knowledge? _knowledge;
    private GameState? _belief;

    public SearchBot(SearchBotOptions? options = null)
    {
        _options = options ?? new SearchBotOptions();
    }

    /// <summary>
    /// A state the game may be in and how the opponents go on from there.
    /// </summary>
    private readonly record struct Scenario(GameState State, Strategy Reply);

    public IReadOnlyDictionary<Hexagon, Command> GetCommands(PlayerGameState view)
    {
        _knowledge = Knowledge.After(_knowledge, view);
        if (Standing.IsDefeated(view.PlayerState))
        {
            return ImmutableDictionary<Hexagon, Command>.Empty;
        }
        _belief = Belief.After(_belief, view, _knowledge, (state, opponent) => Steward.Orders(state, opponent, _assumed), trustsFights: false);
        foreach ((Hexagon hexagon, FightReport fight) in view.Report.Fights)
        {
            if (fight.Armies.GetValueOrDefault(view.PlayerId) == new Army() { Dot = 1 })
            {
                _lostLookouts[hexagon] = view.Turn;
            }
        }
        (Strategy strategy, Hexagon? march) = _options.Horizon > 0 ? Search(view, _belief) : (_default, null);
        Hexagon? post = Lookout.Post(_belief, view, _knowledge, _lostLookouts);
        return Steward.Orders(_belief, view.PlayerId, new Intent(strategy) { March = march }, post).ToImmutableDictionary();
    }

    private (Strategy Strategy, Hexagon? March) Search(PlayerGameState view, GameState belief)
    {
        string player = view.PlayerId;
        // The number of units an opponent has is known well, their types are not.
        ImmutableArray<Scenario> scenarios =
        [
            new Scenario(belief, _steadyReply),
            new Scenario(Belief.Recomposed(belief, player, counter: true), _aggressiveReply),
            new Scenario(Belief.Recomposed(belief, player, counter: false), _steadyReply)
        ];
        (Strategy strategy, Valuation valuation) = ChooseStrategy(player, scenarios);
        return (strategy, ChooseMarch(view, scenarios, strategy, valuation));
    }

    private (Strategy Strategy, Valuation Valuation) ChooseStrategy(string player, ImmutableArray<Scenario> scenarios)
    {
        Valuation plan = Value(_default, Play(scenarios[0], player, _default));
        IEnumerable<(Strategy Strategy, double First)> finalists = _alternatives
            .Where(x => x != _default)
            .Select(x => (Strategy: x, First: Play(scenarios[0], player, x)))
            .OrderByDescending(x => x.First)
            .Take(Finalists);
        Strategy best = _default;
        Valuation bestValuation = plan;
        double threshold = plan.Total + Margin;
        foreach ((Strategy candidate, double first) in finalists)
        {
            Valuation valuation = Value(candidate, first);
            if (valuation.Total > threshold && valuation.IsSafeAgainst(plan))
            {
                best = candidate;
                bestValuation = valuation;
                threshold = valuation.Total;
            }
        }
        return (best, bestValuation);

        Valuation Value(Strategy candidate, double first)
        {
            return new Valuation([first, .. scenarios.Skip(1).Select(x => Play(x, player, candidate))]);
        }
    }

    /// <summary>
    /// The next hexagon of the main army where another one than the strategy says is clearly better, null otherwise.
    /// </summary>
    private Hexagon? ChooseMarch(PlayerGameState view, ImmutableArray<Scenario> scenarios, Strategy strategy, Valuation plan)
    {
        string player = view.PlayerId;
        GameState belief = scenarios[0].State;
        if (Steward.MainArmy(view.PlayerState) is not Hexagon main || IsGuarding(belief, view, main))
        {
            return null;
        }
        Hexagon? best = null;
        double threshold = plan.Total + Margin;
        foreach (Hexagon next in main.Neighbors().Append(main).Where(view.GameSettings.HexagonSettings.ContainsKey))
        {
            if (Steward.StrengthAt(belief, player, strategy, next) < MarchStrength)
            {
                continue;
            }
            Valuation valuation = new([.. scenarios.Select(x => Play(x, player, strategy, next))]);
            if (valuation.Total > threshold && valuation.IsSafeAgainst(plan))
            {
                best = next;
                threshold = valuation.Total;
            }
        }
        return best;
    }

    private double Play(Scenario scenario, string player, Strategy strategy, Hexagon? march = null)
    {
        Intent own = new(strategy) { March = march };
        Intent reply = new(scenario.Reply);
        return Rollout.Play(scenario.State, player, scenario.State.PlayerIds.ToDictionary(x => x, x => x == player ? own : reply), _options.Horizon);
    }

    /// <summary>
    /// Whether the main army stands on own buildings with a force of an opponent near. A rollout
    /// too easily finds a trade of the bases there that is won by a single turn, and the belief
    /// does not know the opponent to a single turn.
    /// </summary>
    private static bool IsGuarding(GameState belief, PlayerGameState view, Hexagon main)
    {
        if (!view.PlayerState.Compounds.ContainsKey(main))
        {
            return false;
        }
        Army near = belief.PlayerStates.Where(x => x.Key != view.PlayerId)
            .SelectMany(x => x.Value.Armies)
            .Where(x => x.Key.DistanceTo(main) <= 3)
            .Select(x => x.Value)
            .Sum();
        Army own = view.PlayerState.Armies[main];
        return 2 * (near.Total - near.Dot) >= own.Total - own.Dot;
    }
}
