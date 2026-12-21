using Simulturn.Bots.Catalog;

namespace Simulturn.Bots.Test;

public sealed class SeatingTest
{
    [Test]
    public void Seat_PutsTheBotOfAPlaceOnThePlayerOfThatPlaceWithTheSeedOfThePlace()
    {
        List<(string Bot, int Seed)> created = [];
        BotEntry Recording(string name) => new(name, seed =>
        {
            created.Add((name, seed));
            return new IdleBot();
        });

        ImmutableDictionary<string, IBot> bots = Seating.Seat(["South", "North"], [Recording("first"), Recording("second")], gameSeed: 7);

        bots.Keys.ShouldBe(["North", "South"], ignoreOrder: true);
        created.ShouldBe([("first", Seating.BotSeed(7, 0)), ("second", Seating.BotSeed(7, 1))]);
    }

    [Test]
    public void Seat_NotAsManyBotsAsPlayers_Throws()
    {
        Should.Throw<ArgumentException>(() => Seating.Seat(["North", "South"], [BotCatalog.Find("idle")], gameSeed: 1));
    }

    [Test]
    public void BotSeed_GivesTheTwoBotsOfAGameIndependentFirstRolls()
    {
        // Seeds a fixed distance apart give System.Random first rolls that follow from each other:
        // one bot would always open with the answer to the other.
        int[,] rolls = new int[3, 3];

        for (int gameSeed = 1; gameSeed <= 900; gameSeed++)
        {
            int first = new Random(Seating.BotSeed(gameSeed, place: 0)).Next(3);
            int second = new Random(Seating.BotSeed(gameSeed, place: 1)).Next(3);
            rolls[first, second]++;
        }

        // 100 per pair of rolls if they are independent.
        rolls.Cast<int>().ShouldAllBe(x => x > 60 && x < 140);
    }

    [Test]
    public void BotSeed_EveryPlaceOfEveryGame_GetsASeedOfItsOwn()
    {
        IEnumerable<int> seeds = Enumerable.Range(-500, 1000)
            .SelectMany(gameSeed => Enumerable.Range(0, Seating.MaxPlaces).Select(place => Seating.BotSeed(gameSeed, place)));

        seeds.ShouldBeUnique();
    }

    [Test]
    [Arguments(-1)]
    [Arguments(Seating.MaxPlaces)]
    public void BotSeed_APlaceOutsideTheGame_Throws(int place)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Seating.BotSeed(1, place));
    }

    [Test]
    public void Find_AnUnknownName_Throws()
    {
        Should.Throw<ArgumentException>(() => BotCatalog.Find("nobody"));
    }
}
