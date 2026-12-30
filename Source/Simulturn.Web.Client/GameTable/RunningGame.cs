using Microsoft.AspNetCore.Components;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What a game that runs means to the table of a player, beside its sheets: the last sheet can be
/// ordered on and handed in, and a clock lies there. Whoever holds the sheets sets it. Without one the
/// sheets are only read.
/// </summary>
/// <param name="IsHandedIn">
/// Whether the last sheet is handed in and the next one still awaited. Nothing is entered meanwhile.
/// </param>
/// <param name="Time">The time on the clock, asked for again and again.</param>
/// <param name="OnEntered">
/// An order was entered or taken back: the last sheet as it is now. Whoever holds the sheets puts it in
/// the place of the old one.
/// </param>
/// <param name="OnHandedIn">
/// The player hands in the last sheet as it is. Whoever holds the sheets adds the one of the next turn
/// once it is there.
/// </param>
public sealed record RunningGame(bool IsHandedIn, Func<TimeSpan> Time, EventCallback<PlayerSheet> OnEntered, EventCallback OnHandedIn);
