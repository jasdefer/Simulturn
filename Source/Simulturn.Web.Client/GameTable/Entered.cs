using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State.Validation;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What came of entering something on the sheet of the open turn. <see cref="Ordering"/> and
/// <see cref="Moving"/> say what a key, a click or a pull means for the commands,
/// <see cref="Try"/> is the only place that puts commands on a sheet. What the engine refuses leaves
/// the sheet as it was, so the commands on it are valid at any time.
/// </summary>
/// <param name="Sheet">The sheet as it is now: the same one if nothing has changed.</param>
/// <param name="Refusal">Why nothing has changed, if the engine refused it; null too where there was nothing to change.</param>
public readonly record struct Entered(PlayerSheet Sheet, CommandValidation? Refusal)
{
    /// <summary>
    /// There was nothing to change.
    /// </summary>
    public static Entered Nothing(PlayerSheet sheet) => new(sheet, null);

    /// <summary>
    /// Puts the commands on the sheet, if the engine accepts them. Of several reasons against them it
    /// tells the one that lasts longest: what the field lacks, then the space, then the matter. Whoever
    /// takes no more orders changes nothing.
    /// </summary>
    public static Entered Try(PlayerSheet sheet, CommandsBuilder commands)
    {
        if (!sheet.View.Standing.TakesOrders(sheet.View.PlayerId))
        {
            return Nothing(sheet);
        }

        CommandValidation? refusal = CommandValidator.Validate(sheet.View, commands.Commands)
            .Cast<CommandValidation?>()
            .MinBy(refusal => refusal!.Value.Value switch
            {
                InsufficientMatter => 2,
                InsufficientSpace => 1,
                _ => 0
            });
        return refusal is null ? new Entered(sheet with { Commands = commands.ToImmutable() }, null) : new Entered(sheet, refusal);
    }
}
