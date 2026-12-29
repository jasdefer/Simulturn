using Shouldly;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Map;

namespace Simulturn.Web.Client.Test;

/// <summary>
/// The keys of the table stand where what they do is, so nothing but this test sees all of them at once.
/// </summary>
public sealed class TableKeysTest
{
    // The browser tells a key by its place on the keyboard and by what it writes there.
    private static readonly (string Code, string Key)[] _keys =
    [
        .. "ABCDEFGHIJKLMNOPQRSTUVWXYZ".Select(letter => ($"Key{letter}", char.ToLowerInvariant(letter).ToString())),
        .. "0123456789".Select(digit => ($"Digit{digit}", digit.ToString())),
        ("ArrowLeft", "ArrowLeft"), ("ArrowRight", "ArrowRight"), ("ArrowUp", "ArrowUp"), ("ArrowDown", "ArrowDown"),
        ("Home", "Home"), ("End", "End"), ("Space", " "), ("Escape", "Escape"), ("Enter", "Enter"), ("Delete", "Delete")
    ];

    [Test]
    public void NoKey_MeansTwoThings()
    {
        foreach ((string code, string key) in _keys)
        {
            Meanings(code, key).Length.ShouldBeLessThanOrEqualTo(1, $"{code}: {string.Join(", ", Meanings(code, key))}");
        }

        // 4 units, 5 buildings, 6 directions, 2 views, 4 keys that leaf, the space bar, Esc and Enter.
        _keys.Count(place => Meanings(place.Code, place.Key).Length == 1).ShouldBe(24);
    }

    private static string[] Meanings(string code, string key)
    {
        (string What, bool Means)[] all =
        [
            ("order", OrderStrip.OfKey(code) is not null),
            ("move", MoveKeys.OfKey(code) is not null),
            ("view", MapViews.OfKey(key) is not null),
            ("leaf", Leafing.AfterKey(5, key, lastTurn: 9) != 5),
            // These two PlayerTable knows itself.
            ("next field", code == "Space"),
            ("lay the slip back", key == "Escape"),
            ("hand in", key == "Enter")
        ];
        return [.. all.Where(meaning => meaning.Means).Select(meaning => meaning.What)];
    }
}
