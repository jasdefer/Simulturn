namespace Simulturn.Core.Setup;

/// <summary>
/// The map types a real game is played on. The arena and the tests that play whole games go
/// through all of them. <see cref="MapGeneratorOptions.Of"/> gives the preset of one.
/// </summary>
public enum MapType
{
    /// <inheritdoc cref="MapGeneratorOptions.HomeOnly"/>
    HomeOnly,

    /// <inheritdoc cref="MapGeneratorOptions.Expansions"/>
    Expansions,

    /// <inheritdoc cref="MapGeneratorOptions.Guarded"/>
    Guarded
}
