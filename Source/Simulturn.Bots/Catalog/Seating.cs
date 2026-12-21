using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog;

/// <summary>
/// Puts bots of the catalog on the players of a game and gives them their seeds. Whoever plays a
/// game between them (the arena, a page of the web app) seats them here, so the same settings
/// always give the same bots the same dice.
/// </summary>
public static class Seating
{
    /// <summary>
    /// The places a game can have: the place of a bot takes the lowest bits of its seed.
    /// </summary>
    public const int MaxPlaces = 16;

    /// <summary>
    /// The bots of one game, keyed by player id: the bot at a place plays the player at the same
    /// place and gets the seed of that place (<see cref="BotSeed"/>) in the game of the settings
    /// (<see cref="GameSettings.Seed"/>). Which player a bot plays is for the caller to say; the
    /// seed follows the place in the lists, not the seat.
    /// </summary>
    /// <exception cref="ArgumentException">There are not as many bots as players, or more than <see cref="MaxPlaces"/>.</exception>
    public static ImmutableDictionary<string, IBot> Seat(GameSettings settings, IReadOnlyList<string> playerIds, IReadOnlyList<BotEntry> bots)
    {
        if (playerIds.Count != bots.Count)
        {
            throw new ArgumentException($"The game has {playerIds.Count} players, {bots.Count} bots are given.", nameof(bots));
        }
        ImmutableDictionary<string, IBot>.Builder seated = ImmutableDictionary.CreateBuilder<string, IBot>();
        for (int place = 0; place < bots.Count; place++)
        {
            seated.Add(playerIds[place], bots[place].Create(BotSeed(settings.Seed, place)));
        }
        return seated.ToImmutable();
    }

    /// <summary>
    /// The seed of the bot at a place of a game. No two places of games whose seeds differ by less
    /// than 2^28 get the same seed, and the seeds of neighbouring places and games share no pattern:
    /// <see cref="Random"/> gives seeds that lie a fixed distance apart first rolls that depend on
    /// each other, so that one bot would always open with the answer to the other.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The place is negative or not below <see cref="MaxPlaces"/>.</exception>
    public static int BotSeed(int gameSeed, int place)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(place);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(place, MaxPlaces);

        // The finalizer of MurmurHash3 is a bijection: every bit of the input changes every bit of
        // the result, and two inputs never give the same one.
        uint hash = unchecked(((uint)gameSeed * (uint)MaxPlaces) + (uint)place);
        hash ^= hash >> 16;
        hash *= 0x85EBCA6B;
        hash ^= hash >> 13;
        hash *= 0xC2B2AE35;
        hash ^= hash >> 16;
        return unchecked((int)hash);
    }
}
