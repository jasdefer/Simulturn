using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;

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

    public static Pioneer? Move(Situation situation, Knowledge knowledge, CommandsBuilder commands, Pioneer? pioneer, Scout? scout, Random random)
    {
        pioneer = Continue(situation, knowledge, commands, pioneer, random);
        MoveFromEmptyHexagons(situation, knowledge, commands, pioneer, scout, random);
        pioneer ??= Start(situation, knowledge, commands, scout, random);
        return pioneer is { } walking ? Walk(situation, knowledge, commands, walking, random) : null;
    }

    /// <summary>
    /// The pioneer goes on, unless it was lost or has arrived. A target taken in the meantime is
    /// replaced by the nearest hexagon still free.
    /// </summary>
    private static Pioneer? Continue(Situation situation, Knowledge knowledge, CommandsBuilder commands, Pioneer? pioneer, Random random)
    {
        if (pioneer is not { } current ||
            current.Position == current.Target ||
            situation.Player.Armies.GetValueOrDefault(current.Position).Dot <= 0)
        {
            return null;
        }
        if (Economy.IsFreeForAPioneer(situation, knowledge, commands, current.Target))
        {
            return current;
        }
        return Situation.Nearest(Economy.FreeFields(situation, knowledge, commands), current.Position, random) is Hexagon target ? current with { Target = target } : null;
    }

    /// <summary>
    /// The dots of a hexagon without matter left move on together: to the nearest own hexagon with
    /// a plane and matter, else after the pioneer, else to the nearest hexagon free for a pioneer.
    /// </summary>
    private static void MoveFromEmptyHexagons(Situation situation, Knowledge knowledge, CommandsBuilder commands, Pioneer? pioneer, Scout? scout, Random random)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        foreach (Hexagon hexagon in situation.Player.Armies.Keys.Order())
        {
            int dots = possible.On(hexagon).Movable.Dot - (pioneer?.Position == hexagon ? 1 : 0) - (scout?.Holds(hexagon) == true ? 1 : 0);
            if (dots <= 0 || knowledge.MatterLeft(hexagon) > 0)
            {
                continue;
            }
            IEnumerable<Hexagon> fields = situation.BuildingSites()
                .Where(x => x != hexagon && situation.Buildings(x, commands).Plane > 0 && knowledge.MatterLeft(x) > 0);
            Hexagon? target = Situation.Nearest(fields, hexagon, random) ?? pioneer?.Target ?? Situation.Nearest(Economy.FreeFields(situation, knowledge, commands), hexagon, random);
            Army army = Army.FromUnit(Unit.Dot, (short)dots);
            if (target is Hexagon destination && Step(situation, knowledge, hexagon, destination, army, random) is Hexagon step)
            {
                commands.Move(hexagon, step, army);
            }
        }
    }

    /// <summary>
    /// A new pioneer leaves when no dot waits for a plane and there is a hexagon free for it, in
    /// time: once the planes train the dots the hexagons still lack before a plane elsewhere could
    /// be done, so that the new hexagon is ready when the others are full. A hexagon that runs out
    /// lacks no more dots, so its harvesters move on in time as well.
    /// </summary>
    private static Pioneer? Start(Situation situation, Knowledge knowledge, CommandsBuilder commands, Scout? scout, Random random)
    {
        if (Economy.PlaneSites(situation, knowledge, commands, null, scout).Any() || !Economy.FreeFields(situation, knowledge, commands).Any())
        {
            return null;
        }
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        int planeDuration = situation.Settings.ConstructionDuration.Plane;
        List<Hexagon> fields = [.. situation.Player.Compounds.Keys.Order()
            .Where(x => situation.Player.Compounds[x].Plane > 0 && knowledge.MatterLeft(x) > 0)];
        foreach (Hexagon hexagon in fields)
        {
            if (possible.On(hexagon).Movable.Dot <= 0 || Situation.Nearest(Economy.FreeFields(situation, knowledge, commands), hexagon, random) is not Hexagon target)
            {
                continue;
            }
            int lead = Economy.WalkTurns(situation, hexagon, target) + planeDuration;
            if (fields.All(x => Economy.MissingDots(situation, knowledge, commands, x) <= Economy.DotTrainingRate(situation, x) * lead))
            {
                return new Pioneer(hexagon, target);
            }
        }
        return null;
    }

    private static Pioneer Walk(Situation situation, Knowledge knowledge, CommandsBuilder commands, Pioneer pioneer, Random random)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        if (possible.On(pioneer.Position).Movable.Dot <= 0 ||
            Step(situation, knowledge, pioneer.Position, pioneer.Target, _oneDot, random) is not Hexagon step)
        {
            return pioneer;
        }
        commands.Move(pioneer.Position, step, _oneDot);
        return pioneer with { Position = step };
    }

    /// <summary>
    /// The hexagon the whole army reaches this turn that lies nearest to the target, or null if
    /// none brings it closer. It avoids hexagons with units of anybody else, except the target.
    /// Equal hexagons are rolled.
    /// </summary>
    public static Hexagon? Step(Situation situation, Knowledge knowledge, Hexagon origin, Hexagon target, Army army, Random random)
    {
        List<Hexagon> steps = [.. Movement.Destinations(situation.Settings, origin, army)
            .Where(x => x.Value == army && (x.Key == target || knowledge.OtherUnits(x.Key) == 0))
            .Select(x => x.Key)];
        if (steps.Count == 0 || steps.Min(target.DistanceTo) >= origin.DistanceTo(target))
        {
            return null;
        }
        return Situation.Nearest(steps, target, random);
    }
}
