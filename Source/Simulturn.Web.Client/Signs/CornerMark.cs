namespace Simulturn.Web.Client.Signs;

/// <summary>
/// What a corner of a field tells. Every kind has its corner and never moves.
/// </summary>
public enum CornerMark
{
    /// <summary>Top right.</summary>
    Research,

    /// <summary>Top left.</summary>
    Fight,

    /// <summary>Bottom left.</summary>
    Cancelled,

    /// <summary>Bottom right.</summary>
    Done
}
