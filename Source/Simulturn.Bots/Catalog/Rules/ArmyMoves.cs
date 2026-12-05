using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// Where the fighting units go. An army defends: it stands at home, where its units are trained,
/// and goes to an own hexagon an opponent is seen at or next to, if it wins there. It attacks the
/// nearest building of an opponent it knows of when it wins clearly (<see cref="RuleBotOptions.AttackSurvivorShare"/>)
/// and what is left destroys a building. Without a known building it searches. When there is no
/// matter left to harvest anywhere, everything attacks, the dots too.
/// </summary>
internal static class ArmyMoves
{
    private static readonly PossibleHexagonOrders _noOrders = new(Army.Empty, Compound.Empty, [], Army.Empty);

    public static void Move(Situation situation, CommandsBuilder commands, RuleBotOptions options, Random random)
    {
        bool finale = IsFinale(situation, commands);
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        foreach (Hexagon hexagon in Situation.Ordered(possible.Hexagons.Keys))
        {
            Army army = possible.Hexagons[hexagon].Movable;
            if (!finale)
            {
                army = army with { Dot = 0 };
            }
            if (army.IsEmpty)
            {
                continue;
            }
            Hexagon? target = finale
                ? Nearest(OpponentHexagons(situation), hexagon) ?? Unexplored(situation, hexagon)
                : Defense(situation, hexagon, army) ?? Attack(situation, hexagon, army, options) ?? situation.Home;
            if (target is Hexagon destination && destination != hexagon &&
                DotMoves.Step(situation, hexagon, destination, army, random) is Hexagon step)
            {
                commands.Move(hexagon, step, army);
            }
        }
    }

    /// <summary>
    /// No income this turn and nothing left to harvest anywhere: waiting gains nothing more.
    /// </summary>
    private static bool IsFinale(Situation situation, CommandsBuilder commands)
    {
        bool harvestLeft = situation.Player.Compounds.Keys.Any(x => situation.Player.Compounds[x].Plane > 0 && situation.KnownMatter(x) > 0);
        return situation.Income.IsEmpty && !harvestLeft && !situation.FreeFields(commands).Any();
    }

    /// <summary>
    /// The own hexagon to defend: home when it is threatened, else the nearest threatened one the
    /// army wins at. Threatened is an own hexagon with buildings or dots that an opponent is seen
    /// at or next to.
    /// </summary>
    private static Hexagon? Defense(Situation situation, Hexagon origin, Army army)
    {
        List<Hexagon> threatened = [.. Situation.Ordered(situation.Player.Compounds.Keys.Union(situation.Player.Armies.Keys))
            .Where(x => situation.ThreatTo(x) > 0)];
        if (threatened.Contains(situation.Home))
        {
            return situation.Home;
        }
        return threatened
            .Where(x => FightForecast.Survivors(situation, army, situation.ThreatTo(x)).Total > 0)
            .OrderBy(origin.DistanceTo)
            .Select(x => (Hexagon?)x)
            .FirstOrDefault();
    }

    /// <summary>
    /// The nearest hexagon with a known building of an opponent the army wins at clearly and
    /// still destroys a building, or an unexplored one when no building is known.
    /// </summary>
    private static Hexagon? Attack(Situation situation, Hexagon origin, Army army, RuleBotOptions options)
    {
        List<Hexagon> targets = [.. OpponentHexagons(situation).OrderBy(origin.DistanceTo)];
        if (targets.Count == 0)
        {
            return Unexplored(situation, origin) is Hexagon unexplored && WinsClearly(situation, army, unexplored, options) ? unexplored : null;
        }
        return targets
            .Where(x => WinsClearly(situation, army, x, options) &&
                !Destruction.Of(situation.Settings, FightForecast.Survivors(situation, army, x), situation.KnownBuildings(x)).IsEmpty)
            .Select(x => (Hexagon?)x)
            .FirstOrDefault();
    }

    private static bool WinsClearly(Situation situation, Army army, Hexagon hexagon, RuleBotOptions options)
    {
        return FightForecast.Survivors(situation, army, hexagon).Total >= Math.Max(1, army.Total * options.AttackSurvivorShare);
    }

    private static IEnumerable<Hexagon> OpponentHexagons(Situation situation)
    {
        return Situation.Ordered(situation.Settings.HexagonSettings.Keys).Where(x => !situation.KnownBuildings(x).IsEmpty);
    }

    /// <summary>
    /// The nearest hexagon seen longest ago, never seen counts as longest. That is where an
    /// opponent may have built without being seen.
    /// </summary>
    private static Hexagon? Unexplored(Situation situation, Hexagon origin)
    {
        return Situation.Ordered(situation.Settings.HexagonSettings.Keys)
            .Where(x => situation.View.Observations.GetValueOrDefault(x)?.Visibility is not (Visibility.Visible or Visibility.Occupied))
            .OrderBy(x => situation.LastSeen(x) ?? -1)
            .ThenBy(origin.DistanceTo)
            .Select(x => (Hexagon?)x)
            .FirstOrDefault();
    }

    private static Hexagon? Nearest(IEnumerable<Hexagon> hexagons, Hexagon origin)
    {
        return hexagons.OrderBy(origin.DistanceTo).Select(x => (Hexagon?)x).FirstOrDefault();
    }
}
