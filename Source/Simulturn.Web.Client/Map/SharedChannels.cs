using System.Collections.Immutable;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The channels that mean the same in every view that fills them.
/// </summary>
internal static class SharedChannels
{
    /// <summary>
    /// The owner with the most of something, or null if nobody has any.
    /// </summary>
    public static FieldOwner? Most(KnownField field, Func<FieldOwner, int> count)
    {
        return field.Owners.Where(owner => count(owner) > 0).MaxBy(count);
    }

    /// <summary>
    /// The border of whoever built on the field, dashed while nothing is finished. Where nobody has,
    /// a building you order gives you one in pencil.
    /// </summary>
    public static FieldBorder? Border(KnownField field, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        if (Builder(field) is { } builder)
        {
            return new FieldBorder(players[builder.PlayerId].Pen, builder.Buildings.IsEmpty ? LineKind.Dashed : LineKind.Solid);
        }
        return field.Owners.FirstOrDefault(owner => !owner.Orders.Constructions.IsEmpty) is { } you
            ? new FieldBorder(players[you.PlayerId].Pen, LineKind.Pencil)
            : null;
    }

    /// <summary>
    /// The mix of the units of an owner with what it gets there, or null where the units were only counted.
    /// A type in training and ordered is one part, dashed: a part each would not fit on the ring, and so
    /// short the two lines look alike. A type of which some are ordered to leave is pale. What is your own is
    /// always seen now.
    /// </summary>
    public static FieldRing? Ring(KnownField field, FieldOwner owner, Pen pen)
    {
        if (owner.UnitsOfUnknownType > 0)
        {
            return null;
        }
        Army inTraining = owner.UnitsInTraining;
        Army leaving = owner.UnitsLeaving;
        ImmutableArray<RingPart> parts =
        [
            .. Parts(owner.Units, _ => LineKind.Solid).Select(part => part with { Leaving = leaving[part.Unit] > 0 }),
            .. Parts(owner.UnitsComing, unit => inTraining[unit] > 0 ? LineKind.Dashed : LineKind.Pencil)
        ];
        return parts.IsEmpty ? null : new FieldRing(pen, parts, Remembered: !field.Viewer.Owns(owner) && field.UnitsSeen.Age > 0);
    }

    /// <summary>
    /// How old what the field shows is, or null for what is seen now. What is your own is always
    /// seen now, and a field that shows nothing has no age.
    /// </summary>
    /// <param name="center">The number the view shows in the middle, if it shows one.</param>
    /// <param name="sight">How current the center is, or without one the border.</param>
    public static int? Age(KnownField field, FieldNumber? center, Sight sight)
    {
        bool showsWhatIsNotYours = center is not null || Builder(field) is { } builder && !field.Viewer.Owns(builder);
        return showsWhatIsNotYours && sight.Age > 0 ? sight.Age : null;
    }

    // Whoever has the most buildings, or where none is finished the most under construction.
    private static FieldOwner? Builder(KnownField field)
    {
        return Most(field, owner => owner.Buildings.Sum()) ?? Most(field, owner => owner.BuildingsInConstruction.Sum());
    }

    private static IEnumerable<RingPart> Parts(Army army, Func<Unit, LineKind> kind)
    {
        return Enum.GetValues<Unit>().Where(unit => army[unit] > 0).Select(unit => new RingPart(unit, army[unit], kind(unit)));
    }
}
