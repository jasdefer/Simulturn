using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class PlayerLabelsTest
{
    [Test]
    public void Watching_CountsThePlayersAndGivesThePensInSeatOrderAndLabelsTheGuard()
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Open with { PlayerIds = Maps.PlayerIds(3) });

        PlayerLabels.Watching(settings).ShouldBe(
            new Dictionary<string, PlayerLabel>
            {
                ["Player01"] = new PlayerLabel("Player 1", Pen.Own),
                ["Player02"] = new PlayerLabel("Player 2", Pen.Second),
                ["Player03"] = new PlayerLabel("Player 3", Pen.Third),
                [Neutral.Id] = new PlayerLabel("Guard", Pen.Neutral)
            },
            ignoreOrder: true);
    }

    [Test]
    public void SeenBy_GivesThePlayerItsOwnPenAndTheOpponentsTheOthersInSeatOrder()
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Open with { PlayerIds = Maps.PlayerIds(3) });

        PlayerLabels.SeenBy(settings, "Player02").ShouldBe(
            new Dictionary<string, PlayerLabel>
            {
                ["Player01"] = new PlayerLabel("Player 1", Pen.Second),
                ["Player02"] = new PlayerLabel("Player 2", Pen.Own),
                ["Player03"] = new PlayerLabel("Player 3", Pen.Third),
                [Neutral.Id] = new PlayerLabel("Guard", Pen.Neutral)
            },
            ignoreOrder: true);
    }

    [Test]
    public void SeenBy_SomebodyWhoDoesNotPlay_Throws()
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Open);

        Should.Throw<ArgumentException>(() => PlayerLabels.SeenBy(settings, "Nobody"));
    }

    [Test]
    public void Watching_MorePlayersThanPens_Throws()
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Open with { PlayerIds = Maps.PlayerIds(6) });

        Should.Throw<ArgumentException>(() => PlayerLabels.Watching(settings));
    }
}
