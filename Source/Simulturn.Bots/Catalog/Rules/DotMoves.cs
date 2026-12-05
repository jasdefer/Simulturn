using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// The dot on its way to claim the target, where it builds a plane.
/// </summary>
internal readonly record struct Pioneer(Hexagon Position, Hexagon Target);

/// <summary>
/// Where the dots go. They stay on their hexagon until it is empty and then move on together.
/// One dot at a time leaves before, the pioneer: a dot no harvest place is left for, or one of a
/// hexagon that runs out before a plane elsewhere could be done.
/// </summary>
internal static class DotMoves
{
    private static readonly Army _oneDot = Army.FromUnit(Unit.Dot, 1);
    private static readonly PossibleHexagonOrders _noOrders = new(Army.Empty, Compound.Empty, [], Army.Empty);

    public static Pioneer? Move(Situation situation, CommandsBuilder commands, Pioneer? pioneer, Random random)
    {
        pioneer = Continue(situation, commands, pioneer, random);
        MoveFromEmptyHexagons(situation, commands, pioneer, random);
        pioneer ??= Start(situation, commands, random);
        return pioneer is { } walking ? Walk(situation, commands, walking, random) : null;
    }

    /// <summary>
    /// The pioneer goes on, unless it was lost or has arrived. A target taken in the meantime is
    /// replaced by the nearest hexagon still free.
    /// </summary>
    private static Pioneer? Continue(Situation situation, CommandsBuilder commands, Pioneer? pioneer, Random random)
    {
        if (pioneer is not { } current ||
            current.Position == current.Target ||
            situation.Player.Armies.GetValueOrDefault(current.Position).Dot <= 0)
        {
            return null;
        }
        if (situation.FreeFields(commands).Contains(current.Target))
        {
            return current;
        }
        return Nearest(situation.FreeFields(commands), current.Position, random) is Hexagon target ? current with { Target = target } : null;
    }

    /// <summary>
    /// The dots of a hexagon without matter left move on together: to the nearest own hexagon with
    /// a plane and matter, else after the pioneer, else to the nearest hexagon to claim.
    /// </summary>
    private static void MoveFromEmptyHexagons(Situation situation, CommandsBuilder commands, Pioneer? pioneer, Random random)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        foreach (Hexagon hexagon in Situation.Ordered(situation.Player.Armies.Keys))
        {
            int dots = Limit(possible, hexagon).Movable.Dot - (pioneer?.Position == hexagon ? 1 : 0);
            if (dots <= 0 || situation.KnownMatter(hexagon) > 0)
            {
                continue;
            }
            IEnumerable<Hexagon> fields = Situation.Ordered(situation.Player.Compounds.Keys.Union(situation.Player.Constructions.Keys.Select(x => x.Hexagon)))
                .Where(x => x != hexagon && situation.Buildings(x, commands).Plane > 0 && situation.KnownMatter(x) > 0);
            Hexagon? target = Nearest(fields, hexagon, random) ?? pioneer?.Target ?? Nearest(situation.FreeFields(commands), hexagon, random);
            Army army = Army.FromUnit(Unit.Dot, (short)dots);
            if (target is Hexagon destination && Step(situation, hexagon, destination, army, random) is Hexagon step)
            {
                commands.Move(hexagon, step, army);
            }
        }
    }

    /// <summary>
    /// A new pioneer leaves when no dot waits for a plane and there is a hexagon to claim: a spare
    /// dot that no harvest place is left for, or a harvester of a hexagon that runs out before a
    /// plane elsewhere could be done, while the player has no other hexagon with matter to go to.
    /// </summary>
    private static Pioneer? Start(Situation situation, CommandsBuilder commands, Random random)
    {
        if (situation.PlaneSites(commands, null).Any() || !situation.FreeFields(commands).Any())
        {
            return null;
        }
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        int planeDuration = situation.Settings.ConstructionDuration.Plane;
        List<Hexagon> fields = [.. Situation.Ordered(situation.Player.Compounds.Keys)
            .Where(x => situation.Player.Compounds[x].Plane > 0 && situation.KnownMatter(x) > 0)];
        foreach (Hexagon hexagon in fields)
        {
            if (Limit(possible, hexagon).Movable.Dot <= 0 || Nearest(situation.FreeFields(commands), hexagon, random) is not Hexagon target)
            {
                continue;
            }
            Army staying = situation.Staying(hexagon, commands);
            bool spare = staying.Dot > situation.Capacity(hexagon) + situation.Constructions(hexagon, commands).Sum();
            bool runsOut = fields.Count == 1 &&
                situation.TurnsUntilEmpty(hexagon) is int turns &&
                turns <= situation.WalkTurns(hexagon, target) + planeDuration;
            if (spare || runsOut)
            {
                return new Pioneer(hexagon, target);
            }
        }
        return null;
    }

    private static Pioneer Walk(Situation situation, CommandsBuilder commands, Pioneer pioneer, Random random)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        if (Limit(possible, pioneer.Position).Movable.Dot <= 0 ||
            Step(situation, pioneer.Position, pioneer.Target, _oneDot, random) is not Hexagon step)
        {
            return pioneer;
        }
        commands.Move(pioneer.Position, step, _oneDot);
        return pioneer with { Position = step };
    }

    /// <summary>
    /// The hexagon the whole army reaches this turn that lies nearest to the target, or null if
    /// none brings it closer. It avoids hexagons with units of anybody else, except the target.
    /// </summary>
    public static Hexagon? Step(Situation situation, Hexagon origin, Hexagon target, Army army, Random random)
    {
        List<Hexagon> steps = [.. Situation.Ordered(Movement.Destinations(situation.Settings, origin, army)
            .Where(x => x.Value == army && (x.Key == target || situation.KnownUnits(x.Key) == 0))
            .Select(x => x.Key))];
        if (steps.Count == 0)
        {
            return null;
        }
        int distance = steps.Min(target.DistanceTo);
        if (distance >= origin.DistanceTo(target))
        {
            return null;
        }
        return Pick(steps.Where(x => target.DistanceTo(x) == distance).ToList(), random);
    }

    private static Hexagon? Nearest(IEnumerable<Hexagon> hexagons, Hexagon origin, Random random)
    {
        List<Hexagon> candidates = [.. Situation.Ordered(hexagons)];
        if (candidates.Count == 0)
        {
            return null;
        }
        int distance = candidates.Min(origin.DistanceTo);
        return Pick(candidates.Where(x => origin.DistanceTo(x) == distance).ToList(), random);
    }

    private static Hexagon Pick(List<Hexagon> hexagons, Random random)
    {
        return hexagons[random.Next(hexagons.Count)];
    }

    private static PossibleHexagonOrders Limit(PossibleOrders possible, Hexagon hexagon)
    {
        return possible.Hexagons.GetValueOrDefault(hexagon) ?? _noOrders;
    }
}
