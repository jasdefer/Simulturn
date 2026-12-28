namespace Simulturn.Web.Client.Drawing;

/// <summary>
/// A point on the screen, in the units of the drawing it belongs to.
/// </summary>
public readonly record struct ScreenPoint(double X, double Y)
{
    public double DistanceTo(ScreenPoint other) => Math.Sqrt((X - other.X) * (X - other.X) + (Y - other.Y) * (Y - other.Y));

    /// <summary>
    /// The point at the given angle and distance. 0° points right, 90° down, as the screen does.
    /// </summary>
    public ScreenPoint Polar(double degrees, double distance)
    {
        double angle = Math.PI / 180 * degrees;
        return new ScreenPoint(X + distance * Math.Cos(angle), Y + distance * Math.Sin(angle));
    }
}
