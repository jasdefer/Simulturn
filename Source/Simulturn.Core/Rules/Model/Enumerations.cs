namespace Simulturn.Core.Rules.Model;

public enum Unit
{
    Dot,
    Triangle,
    Circle,
    Square
}

public enum Building
{
    Plane,
    Axis,
    Dome,
    Pyramid,
    Cube,
}

public enum Upgrade
{
    TriangleExponent,
    CircleExponent,
    SquareExponent,
    StartMatter,
    AxisSpace,
    TriangleStructureDamage,
    CircleStructureDamage,
    SquareStructureDamage,
}

public enum Visibility
{
    /// <summary>
    /// No army of the player is near enough to see anything of the hex. The map itself, with
    /// what the hex started with, is known through the settings.
    /// </summary>
    Mapped = 1,

    /// <summary>
    /// The hex is faintly visible, on the edge of vision.
    /// </summary>
    PartiallyVisible = 2,

    /// <summary>
    /// The hex is clearly visible to the player.
    /// </summary>
    Visible = 3,

    /// <summary>
    /// An army of the player stands on the hex. Seen like <see cref="Visible"/>.
    /// </summary>
    Occupied = 4
}