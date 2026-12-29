using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The mouse pressed on a field of the map, and what becomes of it: a click, if it is let go where it
/// was pressed, or a pull, once it has left that place. A pull comes to something only on one of its
/// destinations. Every step gives the pull as it is afterwards.
/// </summary>
/// <param name="Only">The type whose sign on the ring was pressed, if it was one.</param>
/// <param name="Destinations">Where it can be dropped.</param>
public sealed record MapPull(Hexagon From, Unit? Only, ImmutableArray<Hexagon> Destinations)
{
    /// <summary>The field the mouse has come to.</summary>
    public Hexagon? Over { get; private init; }

    /// <summary>Whether the mouse is still pressed.</summary>
    public bool IsHeld { get; private init; } = true;

    /// <summary>Whether it is a click so far: the mouse has not left the place where it was pressed.</summary>
    public bool IsClick { get; private init; } = true;

    /// <summary>Whether something is being pulled over the map now.</summary>
    public bool IsPulling => IsHeld && !IsClick;

    /// <summary>What it comes to if it is dropped now, or null for nothing.</summary>
    public FieldPull? Target => IsPulling && Over is { } over && Destinations.Contains(over) ? new FieldPull(From, over, Only) : null;

    /// <summary>The mouse comes to a field.</summary>
    public MapPull Enter(Hexagon hexagon) => this with { Over = hexagon };

    /// <summary>The mouse leaves the field it is on, or the sign it was pressed on.</summary>
    public MapPull Leave() => this with { Over = null, IsClick = false };

    /// <summary>
    /// The mouse is let go, or the pull is given up. It stays known whether it was a click: the
    /// browser tells of one afterwards, even if the mouse was away in between.
    /// </summary>
    public MapPull LetGo() => this with { IsHeld = false };
}

/// <summary>
/// Something pulled from one field to another with the mouse.
/// </summary>
/// <param name="Only">The type that was pulled off the ring; without one it was pulled off the field, and it is up to the game who goes.</param>
public readonly record struct FieldPull(Hexagon From, Hexagon To, Unit? Only);
