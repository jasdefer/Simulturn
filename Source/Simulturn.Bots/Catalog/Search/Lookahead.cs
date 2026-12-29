using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Finds out how a player goes on best by playing every way ahead (<see cref="Rollout"/>). It
/// tries the three things a strategy decides badly: how many fields the player lives on, where the
/// main army goes, and which type of unit is trained on the way there. One is chosen after the
/// other, each on top of the best found so far.
/// </summary>
internal static class Lookahead
{
    /// <summary>
    /// The turns the main army keeps a goal, and the turns a type is trained, before the strategy decides again.
    /// </summary>
    private const int GoalTurns = 6;
    private const int TrainingTurns = 6;

    /// <summary>
    /// The threats a player reckons with, and the turns the opponents keep to one.
    /// </summary>
    private const int Threats = 2;
    private const int ThreatTurns = 8;

    /// <summary>
    /// The best intent of the player.
    /// </summary>
    /// <param name="plain">The strategy alone, which every other intent has to beat.</param>
    /// <param name="before">What is left of the intent of the turn before.</param>
    /// <param name="replies">How the others may go on, by player id. An intent is judged by all of them.</param>
    public static Intent Best(GameState state, string player, Intent plain, Intent? before, ImmutableArray<ImmutableDictionary<string, Intent>> replies, int horizon)
    {
        Intent best = plain;
        double bestValue = ValueOf(plain);
        if (before is not null && before != plain)
        {
            Try([before]);
        }
        Intent basis = best;
        Try(OtherFields(plain.Strategy).Select(x => basis with { Strategy = x }));
        basis = best;
        Try(Goals(state, [player], plain.Strategy).Select(x => basis with { Goal = (x, GoalTurns) }));
        basis = best;
        Try(Combat.CounteringUnits.Select(x => basis with { Training = (x, TrainingTurns) }));
        return best;

        void Try(IEnumerable<Intent> candidates)
        {
            foreach (Intent candidate in candidates)
            {
                double value = ValueOf(candidate);
                if (value > bestValue)
                {
                    best = candidate;
                    bestValue = value;
                }
            }
        }

        double ValueOf(Intent intent)
        {
            return new Valuation([.. replies.Select(x => Rollout.Play(state, player, x.SetItem(player, intent), horizon))]).Total;
        }
    }

    /// <summary>
    /// The reply and the threats beside it: the same with the main armies of all others sent to one
    /// goal, those goals that are worst for the player if it follows its strategy alone.
    /// </summary>
    public static ImmutableArray<ImmutableDictionary<string, Intent>> WithThreats(GameState state, string player, Intent plain, ImmutableDictionary<string, Intent> reply, int horizon)
    {
        IEnumerable<ImmutableDictionary<string, Intent>> threats = Goals(state, [.. reply.Keys], plain.Strategy)
            .Select(x => reply.ToImmutableDictionary(y => y.Key, y => y.Value with { Goal = (x, ThreatTurns) }))
            .OrderBy(x => Rollout.Play(state, player, x.SetItem(player, plain), horizon))
            .Take(Threats);
        return [reply, .. threats];
    }

    /// <summary>
    /// The strategy with one field more than it wants, and with no other field than the one the player has.
    /// </summary>
    private static ImmutableArray<Strategy> OtherFields(Strategy strategy)
    {
        return
        [
            strategy with { Fields = strategy.Fields + 1 },
            strategy with { Fields = 1, DotsForAnotherField = double.PositiveInfinity }
        ];
    }

    /// <summary>
    /// Where the main armies of the players could be sent: to everything anybody has built, to the
    /// main armies of the others and to every hexagon worth a plane. Nowhere if none of them has an army.
    /// </summary>
    private static IReadOnlyCollection<Hexagon> Goals(GameState state, ImmutableArray<string> players, Strategy strategy)
    {
        if (players.All(x => Steward.MainArmy(state.PlayerStates[x]) is null))
        {
            return [];
        }
        SortedSet<Hexagon> goals = [.. state.RemainingMatter.Where(x => x.Value > strategy.FieldWorth).Select(x => x.Key)];
        foreach ((string id, PlayerState other) in state.PlayerStates)
        {
            goals.UnionWith(other.Compounds.Keys);
            if (!players.Contains(id) && Steward.MainArmy(other) is Hexagon army)
            {
                goals.Add(army);
            }
        }
        return goals;
    }
}
