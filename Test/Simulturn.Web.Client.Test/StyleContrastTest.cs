using System.Globalization;
using System.Text.RegularExpressions;
using Shouldly;

namespace Simulturn.Web.Client.Test;

/// <summary>
/// Text is readable on paper in the light and in the dark scheme: at least 4.5 to 1 against the surface it stands on.
/// The test reads the colours from the stylesheet, the only place that holds them.
/// </summary>
public sealed partial class StyleContrastTest
{
    private const double Required = 4.5;

    private static readonly string[] _pens = ["pen-own", "pen-second", "pen-third", "pen-fourth", "pen-neutral", "red-pen"];

    private static readonly Dictionary<string, (string Light, string Dark)> _colours = ReadColours();

    [Test]
    [Arguments("ink")]
    [Arguments("pencil")]
    [Arguments("muted")]
    public void WhatWrites_IsReadableOnEverySurface(string colour)
    {
        foreach (string surface in (string[])["paper", "slip", "note"])
        {
            Contrast(_colours[colour].Light, _colours[surface].Light).ShouldBeGreaterThanOrEqualTo(Required, $"{colour} on {surface}, light");
            Contrast(_colours[colour].Dark, _colours[surface].Dark).ShouldBeGreaterThanOrEqualTo(Required, $"{colour} on {surface}, dark");
        }
    }

    [Test]
    public void EveryPen_IsReadableOnPaperAndOnASlip()
    {
        foreach (string pen in _pens)
        {
            foreach (string surface in (string[])["paper", "slip"])
            {
                Contrast(_colours[pen].Light, _colours[surface].Light).ShouldBeGreaterThanOrEqualTo(Required, $"{pen} on {surface}, light");
                Contrast(_colours[pen].Dark, _colours[surface].Dark).ShouldBeGreaterThanOrEqualTo(Required, $"{pen} on {surface}, dark");
            }
        }
    }

    [Test]
    public void YourPen_IsReadableOnTheNote()
    {
        Contrast(_colours["pen-own"].Light, _colours["note"].Light).ShouldBeGreaterThanOrEqualTo(Required);
        Contrast(_colours["pen-own"].Dark, _colours["note"].Dark).ShouldBeGreaterThanOrEqualTo(Required);
    }

    [Test]
    public void TheMainButton_IsReadable()
    {
        Contrast(_colours["slip"].Light, _colours["ink"].Light).ShouldBeGreaterThanOrEqualTo(Required);
        Contrast(_colours["slip"].Dark, _colours["ink"].Dark).ShouldBeGreaterThanOrEqualTo(Required);
    }

    /// <summary>
    /// The one word that stands on wood and not on paper. The surface is the mean of the photo.
    /// </summary>
    [Test]
    [Arguments("clock-word", "clock-button")]
    [Arguments("clock-word-down", "clock-button-down")]
    public void TheButtonOfTheClock_IsReadable(string word, string button)
    {
        Contrast(_colours[word].Light, _colours[button].Light).ShouldBeGreaterThanOrEqualTo(Required);
        Contrast(_colours[word].Dark, _colours[button].Dark).ShouldBeGreaterThanOrEqualTo(Required);
    }

    private static Dictionary<string, (string Light, string Dark)> ReadColours()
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
