namespace Simulturn.Web.Client.Sheets;

/// <summary>
/// Who looks at a field: a player of the game, or somebody who only watches it.
/// </summary>
public union Viewer(SeatedPlayer, Watcher)
{
    /// <summary>
    /// Whether something belongs to the viewer. Nothing belongs to a watcher.
    /// </summary>
    public bool Owns(FieldOwner owner) => this switch
    {
        SeatedPlayer you => you.Owns(owner.PlayerId),
        Watcher => false
    };

    public override string ToString() => Value?.ToString() ?? nameof(Viewer);
}

/// <summary>
/// A player of the game: it sees what its own view tells.
/// </summary>
public sealed record SeatedPlayer(string PlayerId)
{
    public bool Owns(string playerId) => playerId == PlayerId;
}

/// <summary>
/// On no seat: it sees the full state.
/// </summary>
public sealed record Watcher;
