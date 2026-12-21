using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class PensTest
{
    [Test]
    public void Watching_GivesThePensInSeatOrderAndTheNeutralOne()
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Open with { PlayerIds = Maps.PlayerIds(3) });

        Pens.Watching(settings).ShouldBe(
            new Dictionary<string, Pen>
            {
                ["Player01"] = Pen.Own,
                ["Player02"] = Pen.Second,
                ["Player03"] = Pen.Third,
                [Neutral.Id] = Pen.Neutral
            },
            ignoreOrder: true);
    }

    [Test]
    public void Watching_MorePlayersThanPens_Throws()
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Open with { PlayerIds = Maps.PlayerIds(6) });

        Should.Throw<ArgumentException>(() => Pens.Watching(settings));
    }
}
