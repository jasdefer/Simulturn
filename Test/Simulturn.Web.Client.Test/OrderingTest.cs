using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.State.Validation;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sample;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Slips;

namespace Simulturn.Web.Client.Test;

public sealed class OrderingTest
{
    private const string Player = "Player01";

    private static readonly Hexagon _home = new(0, 0);
    private static readonly Hexagon _outpost = new(1, 0);
    private static readonly Hexagon _bare = new(2, 0);

    [Test]
    public void Order_AddsOneToTheCommandsOfTheSheet()
    {
        PlayerSheet sheet = Ordering.Order(Sheet(), _home, Building.Axis).Sheet;
        sheet = Ordering.Order(sheet, _home, Building.Axis).Sheet;
        sheet = Ordering.Order(sheet, _home, Unit.Dot).Sheet;

        Command command = sheet.Commands.ShouldHaveSingleItem().Value;
        command.Construction.ShouldBe(new Compound() { Axis = 2 });
        command.Training.ShouldBe(new Army() { Dot = 1 });
    }

    [Test]
    public void Order_WhatIsRefused_LeavesTheSheetAndSaysWhy()
    {
        PlayerSheet sheet = Sheet();

        Entered entered = Ordering.Order(sheet, _home, Unit.Triangle);

        entered.Sheet.ShouldBeSameAs(sheet);
        entered.Refusal.ShouldNotBeNull().Value.ShouldBeOfType<MissingBuildingForTraining>();
    }

    [Test]
    public void Order_OnceTheGameIsOver_LeavesTheSheetAsItIs()
    {
        PlayerSheet running = Sheet();
        PlayerSheet over = running with { View = running.View with { Standing = running.View.Standing with { Outcome = new Victory(Player) } } };

        Ordering.Order(running, _home, Unit.Dot).Sheet.ShouldNotBeSameAs(running);
        Ordering.Order(over, _home, Unit.Dot).ShouldBe(Entered.Nothing(over));
    }

    [Test]
    public void TakeBack_TheOnlyOrder_LeavesNoCommand()
    {
        PlayerSheet sheet = Ordering.Order(Sheet(), _home, Unit.Dot).Sheet;

        Ordering.TakeBack(sheet, _home, Unit.Dot).Sheet.Commands.ShouldBeEmpty();
    }

    [Test]
    public void TakeBack_WhatIsNotOrdered_LeavesTheSheetAsItIs()
    {
        PlayerSheet sheet = Ordering.Order(Sheet(), _home, Unit.Dot).Sheet;

        Ordering.TakeBack(sheet, _home, Building.Axis).ShouldBe(Entered.Nothing(sheet));
        Ordering.TakeBack(sheet, _outpost, Unit.Dot).ShouldBe(Entered.Nothing(sheet));
    }

    [Test]
    public void Refusal_OfSeveralReasons_IsTheOneThatLastsLongest()
    {
        // No matter at all, no space left and no pyramid; the plane is there.
        PlayerSheet sheet = Sheet(player => player with { Matter = 0, UsedSpace = player.AvailableSpace });

        Ordering.Refusal(sheet, _home, Unit.Triangle).ShouldNotBeNull().Value.ShouldBeOfType<MissingBuildingForTraining>();
        Ordering.Refusal(sheet, _home, Unit.Dot).ShouldNotBeNull().Value.ShouldBeOfType<InsufficientSpace>();
        Ordering.Refusal(sheet, _home, Building.Axis).ShouldNotBeNull().Value.ShouldBeOfType<InsufficientMatter>();
    }

    /// <summary>
    /// The promise of the slip and the map: whatever is clicked and sent in whatever order, the
    /// commands stay valid, and what cannot be ordered always says why.
    /// </summary>
    [Test]
    [Arguments(MapType.HomeOnly)]
    [Arguments(MapType.Expansions)]
    [Arguments(MapType.Guarded)]
    public void AnyClicks_KeepTheCommandsValidAndEveryRefusalHasItsReason(MapType map)
    {
        SampleGame game = SampleGame.Play(MapGeneratorOptions.Of(map), ["rules", "random"]);
        ImmutableArray<PlayerSheet> sheets = game.Sheets(Player);
        Random random = new(1);

        for (int turn = 0; turn < sheets.Length; turn += 5)
        {
            PlayerSheet sheet = sheets[turn] with { Commands = ImmutableDictionary<Hexagon, Command>.Empty };
            if (!sheet.View.Standing.TakesOrders(Player))
            {
                continue;
            }

            ImmutableArray<Hexagon> hexagons = [.. sheet.View.PlayerState.Armies.Keys.Union(sheet.View.PlayerState.Compounds.Keys).Order()];
            for (int click = 0; click < 25; click++)
            {
                Hexagon hexagon = hexagons[random.Next(hexagons.Length)];
                Orderable what = Orderable.All[random.Next(Orderable.All.Length)];
                sheet = random.Next(4) switch
                {
                    0 => Ordering.TakeBack(sheet, hexagon, what).Sheet,
                    1 => Ordering.Order(sheet, hexagon, what).Sheet,
                    _ => AnyMove(sheet, hexagon, random)
                };

                CommandValidator.Validate(sheet.View, sheet.Commands).ShouldBeEmpty($"turn {turn}, {what} on {hexagon}");
                CheckStrip(sheet, hexagon);
            }
        }
    }

    private static PlayerSheet AnyMove(PlayerSheet sheet, Hexagon hexagon, Random random)
    {
        Hexagon neighbor = hexagon + Hexagon.Directions[random.Next(6)];
        Unit unit = Enum.GetValues<Unit>()[random.Next(4)];
        Entered moved = random.Next(6) switch
        {
            0 => Moving.TakeBack(sheet, hexagon, neighbor),
            1 => Moving.Bring(sheet, hexagon, unit, null),
            2 => Moving.Bring(sheet, hexagon, unit, neighbor),
            3 => Moving.Pull(sheet, new FieldPull(hexagon, neighbor, unit)),
            _ => Moving.Send(sheet, hexagon, neighbor)
        };

        if (moved.Refusal is { } refusal)
        {
            moved.Sheet.ShouldBeSameAs(sheet);
            Moving.Sentence(refusal).ShouldNotBeNullOrWhiteSpace();
        }
        return moved.Sheet;
    }

    // The strip offers what the engine says is possible, and has a word and a sentence for the rest.
    private static void CheckStrip(PlayerSheet sheet, Hexagon hexagon)
    {
        PossibleHexagonOrders possible = Orders.Possible(sheet.View, sheet.Commands).On(hexagon);
        if (OrderStrip.Of(sheet, hexagon) is not { } strip)
        {
            possible.Training.IsEmpty.ShouldBeTrue();
            possible.Construction.IsEmpty.ShouldBeTrue();
            return;
        }

        foreach (OrderSign sign in strip.Units.Concat(strip.Buildings))
        {
            int limit = sign.What.Value is Unit unit ? possible.Training[unit] : possible.Construction[(Building)sign.What.Value!];
            (sign.Refusal is null).ShouldBe(limit > 0, $"{sign.What} on {hexagon}");
            (sign.Reason is null).ShouldBe(sign.Refusal is null or InsufficientMatter, $"{sign.What} on {hexagon}");
            strip.Sentence(sign).ShouldNotBeNullOrWhiteSpace();
        }
    }

    private static PlayerSheet Sheet(Func<PlayerState, PlayerState>? change = null)
    {
        GameState state = new(DefaultSettings.Create(Maps.Line(0, 4)
            .SetItem(_home, Maps.Start(Player))
            .SetItem(new Hexagon(4, 0), Maps.Start("Player02"))));
        return TestSheets.Last(Player, change is null ? state : state.WithPlayer(Player, change));
    }
}
