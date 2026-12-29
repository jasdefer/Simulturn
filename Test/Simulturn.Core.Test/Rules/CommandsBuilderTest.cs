using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;

namespace Simulturn.Core.Test.Rules;

public sealed class CommandsBuilderTest
{
    private static readonly Hexagon _origin = new(0, 0);
    private static readonly Hexagon _right = new(1, 0);
    private static readonly Hexagon _left = new(-1, 0);

    [Test]
    public void TakeBackMovement_APart_LeavesTheRestOnItsWay()
    {
        CommandsBuilder commands = new CommandsBuilder()
            .Move(_origin, _right, new Army() { Triangle = 3, Dot = 1 })
            .Move(_origin, _left, new Army() { Triangle = 2 });

        commands.TakeBackMovement(_origin, _right, new Army() { Triangle = 1, Dot = 1 });

        commands.On(_origin).Movements.ShouldBe(
        [
            new MovementOrder() { Destination = _right, Army = new Army() { Triangle = 2 } },
            new MovementOrder() { Destination = _left, Army = new Army() { Triangle = 2 } }
        ]);
    }

    [Test]
    public void TakeBackMovement_Everybody_LeavesNoMovement()
    {
        CommandsBuilder commands = new CommandsBuilder()
            .Train(_origin, new Army() { Dot = 1 })
            .Move(_origin, _right, new Army() { Triangle = 3 });

        commands.TakeBackMovement(_origin, _right, new Army() { Triangle = 3 });

        commands.On(_origin).Movements.ShouldBeEmpty();
        commands.On(_origin).Training.ShouldBe(new Army() { Dot = 1 });
    }

    [Test]
    public void TakeBackMovement_TheOnlyOrder_LeavesNoCommand()
    {
        CommandsBuilder commands = new CommandsBuilder().Move(_origin, _right, new Army() { Dot = 1 });

        commands.TakeBackMovement(_origin, _right, new Army() { Dot = 1 }).ToImmutable().ShouldBeEmpty();
    }

    [Test]
    public void TakeBackMovement_WhatIsNotOnItsWay_Throws()
    {
        CommandsBuilder commands = new CommandsBuilder().Move(_origin, _right, new Army() { Triangle = 1 });

        Should.Throw<ArgumentException>(() => commands.TakeBackMovement(_origin, _right, new Army() { Triangle = 2 }));
        Should.Throw<ArgumentException>(() => commands.TakeBackMovement(_origin, _left, new Army() { Triangle = 1 }));
    }
}
