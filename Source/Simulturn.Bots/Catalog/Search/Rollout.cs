using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Plays a believed state ahead with the engine, every player by its strategy, and judges what comes of it.
/// </summary>
internal static class Rollout
{
    /// <summary>
    /// The turns between two judgements. Their average is less a matter of chance than the end
    /// alone, where a single fight a turn earlier or later turns the sign.
    /// </summary>
    private const int Stride = 3;

    /// <summary>
    /// The weight of the armies against each other beside the worth of everything a player holds.
    /// </summary>
    private const double ClashWeight = 0.15;
    /// <summary>
    /// How well the player stands over the turns, about -1 to 1; a defeat or a victory counts up to half more, the sooner the more.
    /// </summary>
    /// <param name="march">Where the main army of the player goes in the first turn, null where the strategy sends it.</param>
    public static double Play(GameState state, string playerId, Strategy own, Strategy opponent, int turns, Hexagon? march = null)
    {
        Dictionary<string, IReadOnlyDictionary<Hexagon, Command>> commands = [];
        double sum = 0;
        int judgements = (turns + Stride - 1) / Stride;
        for (int turn = 0; turn < turns; turn++)
        {
            foreach (string id in state.PlayerIds)
            {
                commands[id] = id == playerId
                    ? Steward.Orders(state, id, own, march: turn == 0 ? march : null)
                    : Steward.Orders(state, id, opponent);
            }
            state = TurnResolution.Resolve(state, commands).State;
            if (Verdict(state, playerId) is int verdict)
            {
                // Sooner is better for the winner and worse for the loser.
                double value = verdict * (1 + (0.5 * (turns - turn) / turns));
                // The verdict stands for every judgement still to come, so that a win now is never worth less than one later.
                return (sum + (value * (judgements - (turn / Stride)))) / judgements;
            }
            if ((turn + 1) % Stride == 0 || turn + 1 == turns)
            {
                sum += Judge(state, playerId);
            }
        }
        return sum / judgements;
    }

    private static int? Verdict(GameState state, string playerId)
    {
        if (Standing.IsDefeated(state.PlayerStates[playerId]))
        {
            return -1;
        }
        foreach ((string id, PlayerState player) in state.PlayerStates)
        {
            if (id != playerId && !Standing.IsDefeated(player))
            {
                return null;
            }
        }
        return 1;
    }

    private static double Judge(GameState state, string playerId)
    {
        double own = 0;
        double best = 0;
        double fight = 0;
        PlayerState me = state.PlayerStates[playerId];
        // In seat order: a sum of fractions depends on the order.
        foreach (string id in state.PlayerIds)
        {
            PlayerState player = state.PlayerStates[id];
            double worth = Worth(state, player);
            if (id == playerId)
            {
                own = worth;
            }
            else
            {
                best = Math.Max(best, worth);
                fight += Clash(state.GameSettings, me, player);
            }
        }
        return ((own - best) / Math.Max(1, own + best)) + (ClashWeight * fight);
    }

    /// <summary>
    /// The outcome of all fighting units of the two players against each other, from -1 to 1.
    /// </summary>
    private static double Clash(GameSettings settings, PlayerState first, PlayerState second)
    {
        Army own = Fighters(first);
        Army other = Fighters(second);
        if (own.IsEmpty && other.IsEmpty)
        {
            return 0;
        }
        var duel = Combat.Duel(settings,
            new Combatant() { Army = own, UpgradeLevels = first.UpgradeLevels },
            new Combatant() { Army = other, UpgradeLevels = second.UpgradeLevels });
        double strength1 = duel.First.Strength + 1;
        double strength2 = duel.Second.Strength + 1;
        return (strength1 - strength2) / (strength1 + strength2);
    }

    private static Army Fighters(PlayerState player)
    {
        Army sum = Army.Empty;
        foreach (Army army in player.Armies.Values)
        {
            sum += army;
        }
        foreach (Army army in player.Trainings.Values)
        {
            sum += army;
        }
        return sum with { Dot = 0 };
    }

    /// <summary>
    /// What a player holds in matter: units and buildings at their price, the store, and the harvest to come.
    /// </summary>
    private static double Worth(GameState state, PlayerState player)
    {
        GameSettings settings = state.GameSettings;
        if (Standing.IsDefeated(player))
        {
            return 0;
        }
        // In hundredths of a matter: whole numbers add up to the same sum in any order of the dictionaries.
        long worth = player.Matter * 90L;
        foreach ((Hexagon hexagon, Army army) in player.Armies)
        {
            worth += Costs.Training(settings, army with { Dot = 0 }).Matter * 100;
            worth += army.Dot * 4000;
            if (player.Compounds.TryGetValue(hexagon, out Compound compound) && compound.Plane > 0)
            {
                Army harvesters = Army.Min(army, Harvest.Capacity(settings, hexagon));
                worth += Math.Min(settings.Income * harvesters * 1200, state.RemainingMatter.GetValueOrDefault(hexagon) * 70);
            }
        }
        foreach (Army army in player.Trainings.Values)
        {
            worth += Costs.Training(settings, army).Matter * 95;
        }
        foreach ((Hexagon hexagon, Compound compound) in player.Compounds)
        {
            worth += Costs.Construction(settings, compound).Matter * 50;
            if (compound.Plane > 0)
            {
                // A field is worth the harvest it still has in it, far from now.
                worth += Math.Min(40000, state.RemainingMatter.GetValueOrDefault(hexagon) * 8);
            }
        }
        foreach ((TurnHexagon key, Compound compound) in player.Constructions)
        {
            worth += Costs.Construction(settings, compound).Matter * 45;
            if (compound.Plane > 0)
            {
                worth += Math.Min(30000, state.RemainingMatter.GetValueOrDefault(key.Hexagon) * 6);
            }
        }
        foreach ((Upgrade upgrade, byte level) in player.UpgradeLevels)
        {
            for (int i = 0; i < level; i++)
            {
                worth += (settings.NextUpgradeLevel(upgrade, i)?.Cost ?? 0) * 100;
            }
        }
        return worth / 100.0;
    }
}
