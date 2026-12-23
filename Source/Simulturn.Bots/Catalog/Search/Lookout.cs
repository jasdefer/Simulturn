using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Where a dot is worth its place as a lookout. Playing ahead happens in a state that is fully
/// known, so a rollout never sees a reason to look; this rule stands beside the search. The best
/// post sees the buildings and the matter of the opponent, which tell what it trains and what it
/// has earned, from beyond the sight of the units there.
/// </summary>
internal static class Lookout
{
    /// <param name="lost">The hexagons on which a lookout fell, with the turn of its loss.</param>
    public static Hexagon? Post(GameState belief, PlayerGameState view, Knowledge knowledge, IReadOnlyDictionary<Hexagon, int> lost)
    {
        if (lost.Count > 0 && view.Turn - lost.Values.Max() < Math.Min(40, 8 * lost.Count))
        {
            return null;
        }
        GameSettings settings = view.GameSettings;
        PlayerState player = view.PlayerState;
        List<Hexagon> bases = [];
        foreach ((string id, PlayerState opponent) in belief.PlayerStates)
        {
            if (id != view.PlayerId)
            {
                bases.AddRange(opponent.Compounds.Keys);
            }
        }
        if (bases.Count == 0 || player.Compounds.IsEmpty)
        {
            return null;
        }
        int dots = player.Armies.Values.Sum(x => x.Dot);
        if (dots < 8)
        {
            return null;
        }
        Hexagon? best = null;
        double bestScore = double.MinValue;
        foreach (Hexagon hexagon in settings.HexagonSettings.Keys.Order())
        {
            double score = 0;
            bool exposed = settings.HexagonSettings[hexagon].Matter > 0;
            foreach (Hexagon enemy in bases)
            {
                int distance = hexagon.DistanceTo(enemy);
                if (FogOfWar.VisibilityAt(settings, distance) < FogOfWar.StaticObservationThreshold)
                {
                    continue;
                }
                exposed |= FogOfWar.VisibilityAt(settings, distance) >= FogOfWar.UnitObservationThreshold;
                int age = view.Turn - (knowledge.LastSeen(enemy) ?? 0);
                bool here = player.Armies.GetValueOrDefault(hexagon).Dot > 0;
                score += 10 + (here ? 3 : Math.Min(age, 20));
            }
            if (score <= 0 || exposed || belief.NeutralArmies.ContainsKey(hexagon))
            {
                continue;
            }
            int own = player.Compounds.Keys.Min(hexagon.DistanceTo);
            int direct = bases.Min(x => player.Compounds.Keys.Min(x.DistanceTo));
            int toEnemy = bases.Min(hexagon.DistanceTo);
            score -= own + (own + toEnemy <= direct ? 6 : 0);
            foreach ((Hexagon fallen, int turn) in lost)
            {
                score -= fallen.DistanceTo(hexagon) <= 1 ? Math.Max(0, 40 - (view.Turn - turn)) / 2.0 : 0;
            }
            if (score > bestScore)
            {
                best = hexagon;
                bestScore = score;
            }
        }
        return best;
    }
}
