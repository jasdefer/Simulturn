using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.GameTable;

namespace Simulturn.Web.Client.Test;

public sealed class UpgradeNameTest
{
    [Test]
    public void Of_IsWrittenInWords()
    {
        UpgradeName.Of(Upgrade.TriangleStructureDamage).ShouldBe("Triangle structure damage");
    }
}
