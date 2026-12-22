using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// How good a game state is for a player, in matter: what the player owns minus what the
/// opponents own. An army counts partly by its price and partly by what it would keep if all
/// fighting units of both sides met in one fight (<see cref="Combat.Fight"/>), so a mix that
/// counters the opponent and an upgrade are worth what they do to a fight. A defeat outweighs
/// everything. These weights are a guess of the bot, not a rule.
/// </summary>
internal static class Evaluation
{
    /// <summary>
    /// What a defeat is worth. Far more than everything a player can own.
    /// </summary>
    public const double Defeat = 1_000_000;

    private const double ShowdownShare = 0.5;
    private const double BuildingShare = 0.5;
    private const double VacancyShare = 0.5;
    private const int HarvestTurns = 15;
    private const double TurnPenalty = 100;

    /// <param name="turns">The turns played to get to the state: an early victory is worth more, an early defeat less.</param>
    public static double Of(GameSettings settings, GameState state, string playerId, int turns)
    {
        PlayerState player = state.PlayerStates[playerId];
        if (Standing.IsDefeated(player))
        {
            return -Defeat + turns * TurnPenalty;
        }
        double own = Worth(settings, state, player);
        Army ownFighters = Fighters(player);
        double value = 0;
        int opponents = 0;
        foreach ((string opponentId, PlayerState opponent) in state.PlayerStates)
        {
            if (opponentId == playerId)
            {
                continue;
            }
            opponents++;
            if (Standing.IsDefeated(opponent))
            {
                value += Defeat - turns * TurnPenalty + own;
                continue;
            }
            value += own - Worth(settings, state, opponent) + ShowdownShare * Showdown(settings, player, ownFighters, opponent);
        }
        return opponents == 0 ? own : value / opponents;
    }

    /// <summary>
    /// How far a fight of all fighting units of both sides leans to the player, in matter: the
    /// difference of the strengths the two armies have against each other (<see cref="Combat.Duel"/>)
    /// as a share of their sum, times what the armies cost. Even armies give nothing.
    /// </summary>
    private static double Showdown(GameSettings settings, PlayerState player, Army fighters, PlayerState opponent)
    {
        Army opponentFighters = Fighters(opponent);
        if (fighters.IsEmpty && opponentFighters.IsEmpty)
        {
            return 0;
        }
        DuelReport duel = Combat.Duel(
            settings,
            new Combatant() { Army = fighters, UpgradeLevels = player.UpgradeLevels },
            new Combatant() { Army = opponentFighters, UpgradeLevels = opponent.UpgradeLevels });
        double strengths = duel.First.Strength + duel.Second.Strength;
        double lean = strengths <= 0 ? 0 : (duel.First.Strength - duel.Second.Strength) / strengths;
        return lean * (Costs.Training(settings, fighters).Matter + Costs.Training(settings, opponentFighters).Matter);
    }

    private static Army Fighters(PlayerState player)
    {
        Army fighters = Army.Empty;
        foreach (Army army in player.Armies.Values)
        {
            fighters += army;
        }
        return fighters with { Dot = 0 };
    }

    /// <summary>
    /// What the player owns: its matter and its units at their price, its buildings at a part of
    /// theirs (a building is worth what it is used for, and that shows in the units and the
    /// matter), and what its planes bring in the next turns: the income of the harvesters there
    /// and a part of the income of the ones still missing. An upgrade counts nothing here: it
    /// shows in the fight and in the space.
    /// </summary>
    private static double Worth(GameSettings settings, GameState state, PlayerState player)
    {
        double worth = player.Matter;
        Army units = Army.Empty;
        Compound buildings = Compound.Empty;
        foreach (Army army in player.Armies.Values)
        {
            units += army;
        }
        foreach (Army training in player.Trainings.Values)
        {
            units += training;
        }
        foreach ((Hexagon hexagon, Compound compound) in player.Compounds)
        {
            buildings += compound;
            int left = state.RemainingMatter.GetValueOrDefault(hexagon);
            if (compound.Plane > 0 && left > 0)
            {
                Army army = player.Armies.GetValueOrDefault(hexagon);
                double income = Harvest.Of(settings, hexagon, army, compound, Compound.Empty, left).Matter;
                double full = settings.Income * Harvest.Capacity(settings, hexagon);
                worth += Math.Min(left, HarvestTurns * (income + VacancyShare * Math.Max(0, full - income)));
            }
        }
        foreach (Compound construction in player.Constructions.Values)
        {
            buildings += construction;
        }
        return worth + Costs.Training(settings, units).Matter + BuildingShare * Costs.Construction(settings, buildings).Matter;
    }
}
