namespace Simulturn.Core.Assessment;

/// <summary>
/// A value a player knows, with the turn it was seen in. Without a turn the hexagon was never
/// seen and the value is what the map started with; a value of the current turn is what the
/// player sees right now.
/// </summary>
public readonly record struct Known<T>(T Value, ushort? SeenIn);
