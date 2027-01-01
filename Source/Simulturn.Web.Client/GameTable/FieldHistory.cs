using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What the player at the table knows of the past of one field.
/// </summary>
/// <param name="Before">
/// What happened on the field before the turn that is looked at, the last of it first. What happened in
/// that turn itself is no past yet: it is told by its field (<see cref="KnownField.Happened"/>).
/// </param>
/// <param name="Matter">The matter of the field as it was known on every sheet, the start first.</param>
public sealed record FieldHistory(ImmutableArray<FieldEvent> Before, ImmutableArray<int> Matter)
{
    /// <param name="sheets">The sheets up to the one that is looked at.</param>
    public static FieldHistory Of(IReadOnlyList<PlayerSheet> sheets, Hexagon hexagon)
    {
        return new FieldHistory(
            [.. sheets.SkipLast(1).Reverse().Select(sheet => FieldEvent.Of(sheet, hexagon)).OfType<FieldEvent>()],
            [.. sheets.Select(sheet => sheet.Knowledge.Matter(hexagon).Value)]);
    }
}
