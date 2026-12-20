using System.Globalization;
using System.Text.RegularExpressions;
using Shouldly;

namespace Simulturn.Web.Client.Test;

/// <summary>
/// Text is readable on paper and on the board: at least 4.5 to 1 against the surface it stands on.
/// The test reads the colours from the stylesheet, the only place that holds them.
/// </summary>
public sealed partial class StyleContrastTest
{
    private const double Required = 4.5;

    private static readonly string[] _pens = ["pen-own", "pen-second", "pen-third", "pen-fourth", "pen-neutral", "red-pen"];

    private static readonly Dictionary<string, (string Paper, string Board)> _colours = ReadColours();

    [Test]
    [Arguments("ink")]
    [Arguments("pencil")]
    [Arguments("muted")]
    public void WhatWrites_IsReadableOnEverySurface(string colour)
    {
        foreach (string surface in (string[])["paper", "slip", "desk"])
        {
            Contrast(_colours[colour].Paper, _colours[surface].Paper).ShouldBeGreaterThanOrEqualTo(Required, $"{colour} on {surface}, paper");
            Contrast(_colours[colour].Board, _colours[surface].Board).ShouldBeGreaterThanOrEqualTo(Required, $"{colour} on {surface}, board");
        }
    }

    [Test]
    public void EveryPen_IsReadableOnPaperAndOnASlip()
    {
        foreach (string pen in _pens)
        {
            foreach (string surface in (string[])["paper", "slip"])
            {
                Contrast(_colours[pen].Paper, _colours[surface].Paper).ShouldBeGreaterThanOrEqualTo(Required, $"{pen} on {surface}, paper");
                Contrast(_colours[pen].Board, _colours[surface].Board).ShouldBeGreaterThanOrEqualTo(Required, $"{pen} on {surface}, board");
            }
        }
    }

    [Test]
    public void TheMainButton_IsReadable()
    {
        Contrast(_colours["slip"].Paper, _colours["ink"].Paper).ShouldBeGreaterThanOrEqualTo(Required);
        Contrast(_colours["slip"].Board, _colours["ink"].Board).ShouldBeGreaterThanOrEqualTo(Required);
    }

    private static Dictionary<string, (string Paper, string Board)> ReadColours()
    {
        string stylesheet = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "style.css"));
        return ColourVariable().Matches(stylesheet)
            .ToDictionary(match => match.Groups[1].Value, match => (match.Groups[2].Value, match.Groups[3].Value));
    }

    private static double Contrast(string first, string second)
    {
        double lighter = Math.Max(Luminance(first), Luminance(second));
        double darker = Math.Min(Luminance(first), Luminance(second));
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Luminance(string colour)
    {
        double Channel(int start)
        {
            double value = int.Parse(colour.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
    }

    [GeneratedRegex(@"--([a-z-]+):\s*light-dark\((#[0-9a-f]{6}),\s*(#[0-9a-f]{6})\)")]
    private static partial Regex ColourVariable();
}
