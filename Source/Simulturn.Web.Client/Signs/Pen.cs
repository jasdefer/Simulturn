namespace Simulturn.Web.Client.Signs;

/// <summary>
/// Whose something is, told by its colour. The pens belong to a perspective, not to a seat: your own
/// things are always drawn with <see cref="Own"/>. Ink is no player, it is the interface.
/// </summary>
public enum Pen
{
    Ink,
    Own,
    Second,
    Third,
    Fourth,
    Neutral,

    /// <summary>The red pen: what goes away. Losses, cancelled orders and what is taken back while Shift is held.</summary>
    Red
}

public static class PenExtensions
{
    extension(Pen pen)
    {
        /// <summary>
        /// The class of the stylesheet that sets the colour of everything drawn inside it.
        /// </summary>
        public string CssClass => pen switch
        {
            Pen.Ink => "pen-ink",
            Pen.Own => "pen-own",
            Pen.Second => "pen-second",
            Pen.Third => "pen-third",
            Pen.Fourth => "pen-fourth",
            Pen.Neutral => "pen-neutral",
            Pen.Red => "pen-red",
            _ => throw new ArgumentOutOfRangeException(nameof(pen), pen, "Unknown pen.")
        };
    }
}
