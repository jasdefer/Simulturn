using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Signs;
using Simulturn.Web.Client.Slips;

namespace Simulturn.Web.Client.Test;

public sealed class OrderChangesTest
{
    private static readonly Hexagon _field = new(0, 0);
    private static readonly Hexagon _right = Hexagon.Directions[0];
    private static readonly Hexagon _left = Hexagon.Directions[3];

    [Test]
    public void OneMoreOrLess_IsDrawnOrRubbedOutHoweverManyThereAre()
    {
        CommandsBuilder one = new CommandsBuilder().Train(_field, new Army() { Square = 1 });
        CommandsBuilder two = new CommandsBuilder().Train(_field, new Army() { Square = 2 });

        ShouldChange(new CommandsBuilder(), one, drawn: ["Square"]);
        ShouldChange(one, two, drawn: ["Square"]);
        ShouldChange(two, one, rubbed: ["Square"]);
        ShouldChange(one, new CommandsBuilder(), rubbed: ["Square"]);
    }

    [Test]
    public void AnOrder_IsDrawnWithTheStrokesOfItsSign()
    {
        OrderChanges changes = Between(new CommandsBuilder(), new CommandsBuilder().Construct(_field, new Compound() { Cube = 1 }));

        SignStrokes strokes = changes.Drawn.ShouldHaveSingleItem().Strokes;
        strokes.Paths.ShouldBe(SignStrokes.Of(Building.Cube).Paths);
        strokes.Heavy.ShouldBeTrue();
    }

    [Test]
    public void AnArrow_IsDrawnWhenSomebodyGoesAndRubbedOutWhenNobodyDoes()
    {
        CommandsBuilder going = Going(_right, new Army() { Triangle = 2 });

        ShouldChange(new CommandsBuilder(), going, drawn: [Arrow(_right)]);
        ShouldChange(going, new CommandsBuilder(), rubbed: [Arrow(_right)]);
    }

    [Test]
    public void AnArrowThatTurns_IsBoth()
    {
        ShouldChange(Going(_right, new Army() { Triangle = 2 }), Going(_left, new Army() { Triangle = 2 }), drawn: [Arrow(_left)], rubbed: [Arrow(_right)]);
    }

    [Test]
    public void AnotherNumberOnAnArrow_IsOnlyWritten()
    {
        CommandsBuilder going = Going(_right, new Army() { Triangle = 2 });

        ShouldChange(going, Going(_right, new Army() { Triangle = 2, Dot = 1 }));
        ShouldChange(going, Going(_right, new Army() { Triangle = 1 }));
    }

    [Test]
    public void EverythingTakenBackAtOnce_IsRubbedOutTogether()
    {
        CommandsBuilder all = Going(_right, new Army() { Triangle = 2 }).Train(_field, new Army() { Dot = 1 }).Construct(_field, new Compound() { Axis = 2 });

        ShouldChange(all, new CommandsBuilder(), rubbed: ["Dot", "Axis", Arrow(_right)]);
    }

    [Test]
    public void AnotherField_IsNoneOfThisOne()
    {
        ShouldChange(new CommandsBuilder(), new CommandsBuilder().Train(_right, new Army() { Dot = 1 }).Move(_right, _field, new Army() { Dot = 1 }));
    }

    private static void ShouldChange(CommandsBuilder before, CommandsBuilder after, string[]? drawn = null, string[]? rubbed = null)
    {
        OrderChanges changes = Between(before, after);
        changes.Drawn.Select(order => order.Name).ShouldBe(drawn ?? []);
        changes.Rubbed.ShouldBe(rubbed ?? []);
    }

    private static OrderChanges Between(CommandsBuilder before, CommandsBuilder after) => OrderChanges.On(_field, before.Commands, after.Commands);

    private static CommandsBuilder Going(Hexagon destination, Army army) => new CommandsBuilder().Move(_field, destination, army);

    private static string Arrow(Hexagon destination) => new FieldWay(_field, destination).Name;
}
