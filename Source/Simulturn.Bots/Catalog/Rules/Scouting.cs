using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// The dot that watches the buildings of an opponent: on its way to its post or standing there.
/// </summary>
internal readonly record struct Scout(Hexagon Position, Hexagon Post)
{
    /// <summary>
    /// The scout stands on the hexagon this turn and keeps its dot there.
    /// </summary>
    public bool Holds(Hexagon hexagon)
    {
        return Position == Post && Position == hexagon;
    }
}

/// <summary>
/// Sends one dot to watch the buildings of an opponent, so that the bot learns what it trains
/// (<see cref="Situation.OpponentTrainingSlots"/>) before its army meets it. The post is a
/// hexagon from which the buildings are seen but whose units the base does not see: as far from
/// the base as the buildings are seen (<see cref="GameSettings.PartialVisibilityRange"/>), and
/// farther than units are (<see cref="GameSettings.VisibilityRange"/>). The base watched is the
/// known one with the most training buildings. The scout is a dot no harvest place is left for,
/// so it costs no income; a lost scout is replaced by the next such dot.
/// </summary>
internal static class Scouting
{
    private static readonly Army _oneDot = Army.FromUnit(Unit.Dot, 1);

    public static Scout? Move(Situation situation, CommandsBuilder commands, Scout? scout, Random random)
    {
        if (scout is { } current && situation.Player.Armies.GetValueOrDefault(current.Position).Dot <= 0)
        {
            scout = null;
        }
        if (Base(situation) is not Hexagon watched)
        {
            return scout;
        }
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        if (scout is not { } walking)
        {
            List<Hexagon> origins = [.. Situation.Ordered(possible.Hexagons.Keys)
                .Where(x => possible.Hexagons[x].Movable.Dot > 0 && situation.MissingDots(x, commands) < 0)];
            if (origins.Count == 0)
            {
                return null;
            }
            Hexagon origin = origins.OrderBy(watched.DistanceTo).First();
            walking = new Scout(origin, origin);
        }
        if (!IsPost(situation, walking.Post, watched))
        {
            walking = walking with { Post = Post(situation, walking.Position, watched, random) ?? walking.Position };
        }
        if (walking.Position == walking.Post ||
            possible.Hexagons.GetValueOrDefault(walking.Position)?.Movable.Dot is not > 0 ||
            DotMoves.Step(situation, walking.Position, walking.Post, _oneDot, random) is not Hexagon step)
        {
            return walking;
        }
        commands.Move(walking.Position, step, _oneDot);
        return walking with { Position = step };
    }

    /// <summary>
    /// The known hexagon of an opponent seen longest ago, one never seen first; where that is
    /// equal the one with the most training buildings, then the nearest to home. A base the scout
    /// sees is seen now, so with several bases it goes on to the next one.
    /// </summary>
    private static Hexagon? Base(Situation situation)
    {
        return Situation.Ordered(situation.Settings.HexagonSettings.Keys)
            .Select(x => (Hexagon: x, Buildings: situation.KnownBuildings(x)))
            .Where(x => !x.Buildings.IsEmpty)
            .OrderBy(x => situation.LastSeen(x.Hexagon) ?? -1)
            .ThenByDescending(x => Occupancy.TrainingSlots(x.Buildings).Total - Occupancy.TrainingSlots(x.Buildings).Dot)
            .ThenBy(x => situation.Home.DistanceTo(x.Hexagon))
            .Select(x => (Hexagon?)x.Hexagon)
            .FirstOrDefault();
    }

    private static bool IsPost(Situation situation, Hexagon hexagon, Hexagon watched)
    {
        int distance = hexagon.DistanceTo(watched);
        return situation.Settings.HexagonSettings.ContainsKey(hexagon) &&
            distance <= situation.Settings.PartialVisibilityRange &&
            distance > situation.Settings.VisibilityRange;
    }

    /// <summary>
    /// The post nearest to the scout; equal ones are rolled.
    /// </summary>
    private static Hexagon? Post(Situation situation, Hexagon position, Hexagon watched, Random random)
    {
        List<Hexagon> posts = [.. Situation.Ordered(situation.Settings.HexagonSettings.Keys).Where(x => IsPost(situation, x, watched))];
        if (posts.Count == 0)
        {
            return null;
        }
        int distance = posts.Min(position.DistanceTo);
        List<Hexagon> nearest = [.. posts.Where(x => position.DistanceTo(x) == distance)];
        return nearest[random.Next(nearest.Count)];
    }
}
