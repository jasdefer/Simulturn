namespace Simulturn.Games.Test;

public sealed class RedCheckProbe
{
    [Test]
    public void Fails() => true.ShouldBeFalse();
}
