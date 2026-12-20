using Simulturn.Core.Extensions;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.State.Validation;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using System.Collections.Immutable;

namespace Simulturn.Core.Test.Rules;

/// <summary>
/// The research rules of <see cref="CommandValidator.Validate"/> and <see cref="StateValidator.Validate"/>
/// (work item research-cost-and-duration): one pending research per upgrade and per hexagon, the
/// next level only after the previous one completed, never beyond the table, never on a hexagon
/// without the upgrade or without a dot, and the last dot stays until the research completes.
/// </summary>
public sealed class ResearchValidationTest
{
    private static readonly Hexagon _start = new(-1, 0);
    private static readonly Hexagon _center = new(0, 0);
    private static readonly Hexagon _opponentStart = new(1, 0);

    /// <summary>
    /// A line of three hexagons. The triangle upgrade (two levels in <see cref="TestSettings"/>) is researchable
    /// on Player01's start and on the center, the circle upgrade only on Player01's start. Player02's
    /// start offers nothing. The start hexagons hold no matter, so the players' matter never changes through income.
    /// </summary>
    private static readonly ImmutableDictionary<Hexagon, HexagonSettings> _map = Maps.Line(-1, 1)
        .SetItem(_start, Maps.Start("Player01", matter: 0).WithResearch(Upgrade.TriangleExponent, Upgrade.CircleExponent))
        .SetItem(_center, Maps.Hexagon().WithResearch(Upgrade.TriangleExponent))
        .SetItem(_opponentStart, Maps.Start("Player02", matter: 0));

    private static readonly GameSettings _richSettings = TestSettings.Create(_map, startMatter: 5000);

    private static Dictionary<string, Dictionary<Hexagon, Command>> Research(string playerId, params Hexagon[] hexagons)
    {
        return Research(playerId, Upgrade.TriangleExponent, hexagons);
    }

    private static Dictionary<string, Dictionary<Hexagon, Command>> Research(string playerId, Upgrade upgrade, params Hexagon[] hexagons)
    {
        return hexagons
            .Select(hexagon => (playerId, hexagon, new Command() { Research = upgrade }))
            .CommandsToDictionary();
    }

    private static Dictionary<string, Dictionary<Hexagon, Command>> MoveDotsToCenter(short dots)
    {
        return DictionaryExtensions.MovementsToDictionary([("Player01", _start, _center, new Army() { Dot = dots })]);
    }

    private static List<CommandValidation> Validate(GameState state, Dictionary<string, Dictionary<Hexagon, Command>> commands)
    {
        return CommandValidator.Validate(state, "Player01", commands["Player01"]).ToList();
    }

    [Test]
    public void ResearchOnAnOfferingHexagonWithADot_IsAccepted()
    {
        var state = new GameState(_richSettings);

        Validate(state, Research("Player01", _start)).ShouldBeEmpty();
    }

    [Test]
    public void ResearchAfterLastLevelIsCompleted_YieldsUpgradeExceedsAvailableLevel()
    {
        // Arrange: both levels researched one after the other and completed.
        var state = new GameState(_richSettings)
            .AfterTurn(Research("Player01", _start))
            .PlayUntilResearchesComplete("Player01")
            .AfterTurn(Research("Player01", _start))
            .PlayUntilResearchesComplete("Player01");
        state.PlayerStates["Player01"].UpgradeLevels[Upgrade.TriangleExponent].ShouldBe((byte)2);

        // Act
        var validations = Validate(state, Research("Player01", _start));

        // Assert
        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<UpgradeExceedsAvailableLevel>();
        validation.Hexagon.ShouldBe(_start);
        validation.Upgrade.ShouldBe(Upgrade.TriangleExponent);
        validation.CompletedLevels.ShouldBe((byte)2);
        validation.MaxLevel.ShouldBe(2);
    }

    [Test]
    public void SameUpgradeOnAnotherHexagonWhileItIsPending_YieldsUpgradeAlreadyInResearch()
    {
        // Arrange: a dot on the center, the triangle upgrade pending at the start.
        var state = new GameState(_richSettings)
            .AfterTurn(MoveDotsToCenter(1))
            .AfterTurn(Research("Player01", _start));

        // Act
        var validations = Validate(state, Research("Player01", _center));

        // Assert
        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<UpgradeAlreadyInResearch>();
        validation.Hexagon.ShouldBe(_center);
        validation.Upgrade.ShouldBe(Upgrade.TriangleExponent);
    }

    [Test]
    public void SameUpgradeOnTheSameHexagonWhileItIsPending_YieldsUpgradeAlreadyInResearchAndHexagonAlreadyResearching()
    {
        // Arrange: the triangle upgrade pending at the start.
        var state = new GameState(_richSettings)
            .AfterTurn(Research("Player01", _start));

        // Act
        var validations = Validate(state, Research("Player01", _start));

        // Assert
        validations.Count.ShouldBe(2);
        validations.ShouldContain(x => x.Value is UpgradeAlreadyInResearch);
        validations.ShouldContain(x => x.Value is HexagonAlreadyResearching);
    }

    [Test]
    public void SameUpgradeOnTwoHexagonsInOneTurn_YieldsUpgradeRequestedOnMultipleHexagonsForEveryCommandInAnyOrder()
    {
        // Arrange: a dot on the center, so both hexagons could research.
        var state = new GameState(_richSettings)
            .AfterTurn(MoveDotsToCenter(1));

        // Act: the same two commands in both enumeration orders.
        var validationsStartFirst = Validate(state, Research("Player01", _start, _center));
        var validationsCenterFirst = Validate(state, Research("Player01", _center, _start));

        // Assert: both commands are reported, and the order does not change the result.
        validationsStartFirst.Count.ShouldBe(2);
        validationsStartFirst.ShouldAllBe(x => x.Value is UpgradeRequestedOnMultipleHexagons);
        validationsStartFirst.Select(x => x.Value).Cast<UpgradeRequestedOnMultipleHexagons>().Select(x => x.Hexagon).ShouldBe([_start, _center], ignoreOrder: true);
        validationsStartFirst.Select(x => x.Value).Cast<UpgradeRequestedOnMultipleHexagons>().ShouldAllBe(x => x.Upgrade == Upgrade.TriangleExponent && x.RequestedCount == 2);
        validationsCenterFirst.ShouldBe(validationsStartFirst, ignoreOrder: true);
    }

    [Test]
    public void OtherUpgradeOnAHexagonWithAPendingResearch_YieldsHexagonAlreadyResearching()
    {
        // Arrange: the triangle upgrade pending at the start.
        var state = new GameState(_richSettings)
            .AfterTurn(Research("Player01", _start));

        // Act
        var validations = Validate(state, Research("Player01", Upgrade.CircleExponent, _start));

        // Assert
        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<HexagonAlreadyResearching>();
        validation.Hexagon.ShouldBe(_start);
        validation.Upgrade.ShouldBe(Upgrade.CircleExponent);
        validation.UpgradeInResearch.ShouldBe(Upgrade.TriangleExponent);
    }

    [Test]
    public void DifferentUpgradesOnDifferentHexagons_AreAccepted()
    {
        // Arrange: a dot on the center, the triangle upgrade pending there.
        var state = new GameState(_richSettings)
            .AfterTurn(MoveDotsToCenter(1))
            .AfterTurn(Research("Player01", _center));

        // Act
        var validations = Validate(state, Research("Player01", Upgrade.CircleExponent, _start));

        // Assert
        validations.ShouldBeEmpty();
    }

    [Test]
    public void ResearchOnHexagonWithoutTheUpgrade_YieldsUpgradeNotResearchableOnHexagon()
    {
        var state = new GameState(_richSettings);

        var validations = CommandValidator.Validate(state, "Player02", Research("Player02", _opponentStart)["Player02"]).ToList();

        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<UpgradeNotResearchableOnHexagon>();
        validation.PlayerId.ShouldBe("Player02");
        validation.Hexagon.ShouldBe(_opponentStart);
        validation.Upgrade.ShouldBe(Upgrade.TriangleExponent);
    }

    [Test]
    public void ResearchOnHexagonWithoutADot_YieldsUpgradeRequiresDot()
    {
        var state = new GameState(_richSettings);

        var validations = Validate(state, Research("Player01", _center));

        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<ResearchRequiresDot>();
        validation.Hexagon.ShouldBe(_center);
        validation.Upgrade.ShouldBe(Upgrade.TriangleExponent);
    }

    [Test]
    public void ResearchWithoutEnoughMatter_YieldsInsufficientMatter()
    {
        var state = new GameState(TestSettings.Create(_map, startMatter: 149));

        var validations = Validate(state, Research("Player01", _start));

        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<InsufficientMatter>();
        validation.Required.ShouldBe(150);
        validation.Available.ShouldBe(149);
    }

    [Test]
    public void SecondLevel_CostsTheSecondLevel()
    {
        // Arrange: level 1 paid (150) and completed, 174 matter left, level 2 costs 175.
        var state = new GameState(TestSettings.Create(_map, startMatter: 324))
            .AfterTurn(Research("Player01", _start))
            .PlayUntilResearchesComplete("Player01");
        state.PlayerStates["Player01"].Matter.ShouldBe(174);

        // Act
        var validations = Validate(state, Research("Player01", _start));

        // Assert
        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<InsufficientMatter>();
        validation.Required.ShouldBe(175);
        validation.Available.ShouldBe(174);
    }

    [Test]
    public void MovingTheLastDotOffAPendingResearch_YieldsMovementLeavesResearchWithoutDot()
    {
        // Arrange: the triangle upgrade pending at the start, five dots there.
        var state = new GameState(_richSettings)
            .AfterTurn(Research("Player01", _start));

        // Act
        var validations = Validate(state, MoveDotsToCenter(5));

        // Assert
        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<MovementLeavesResearchWithoutDot>();
        validation.Hexagon.ShouldBe(_start);
        validation.Upgrade.ShouldBe(Upgrade.TriangleExponent);
    }

    [Test]
    public void MovingSomeDotsOffAPendingResearch_IsAccepted()
    {
        var state = new GameState(_richSettings)
            .AfterTurn(Research("Player01", _start));

        Validate(state, MoveDotsToCenter(4)).ShouldBeEmpty();
    }

    [Test]
    public void MovingTheLastDotOffARequestedResearch_YieldsMovementLeavesResearchWithoutDot()
    {
        // Arrange: a research and a movement of all dots in the same command.
        var state = new GameState(_richSettings);
        var commands = MoveDotsToCenter(5);
        commands["Player01"][_start] = commands["Player01"][_start] with { Research = Upgrade.TriangleExponent };

        // Act
        var validations = Validate(state, commands);

        // Assert
        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<MovementLeavesResearchWithoutDot>();
        validation.Hexagon.ShouldBe(_start);
        validation.Upgrade.ShouldBe(Upgrade.TriangleExponent);
    }

    [Test]
    public void SwappingTheDotOfAPendingResearch_IsAccepted()
    {
        // Arrange: one dot on the center with a pending research, four at the start.
        var state = new GameState(_richSettings)
            .AfterTurn(MoveDotsToCenter(1))
            .AfterTurn(Research("Player01", _center));

        // Act: the dot leaves the center while another one arrives.
        var swap = DictionaryExtensions.MovementsToDictionary([
            ("Player01", _center, _start, new Army() { Dot = 1 }),
            ("Player01", _start, _center, new Army() { Dot = 1 })
        ]);

        // Assert
        Validate(state, swap).ShouldBeEmpty();
    }

    [Test]
    public void IsValid_CompletedAndPendingLevelsBeyondTheTable_YieldsUpgradeLevelsExceedTable()
    {
        // Arrange: one pending research, then both levels marked completed behind the engine's back.
        var state = new GameState(_richSettings)
            .AfterTurn(Research("Player01", _start));
        var player = state.PlayerStates["Player01"] with
        {
            UpgradeLevels = ImmutableDictionary<Upgrade, byte>.Empty.Add(Upgrade.TriangleExponent, 2)
        };
        state = state with { PlayerStates = state.PlayerStates.SetItem("Player01", player) };

        // Act
        var validations = StateValidator.Validate(state).ToList();

        // Assert
        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<UpgradeLevelsExceedTable>();
        validation.PlayerId.ShouldBe("Player01");
        validation.Upgrade.ShouldBe(Upgrade.TriangleExponent);
        validation.CompletedLevels.ShouldBe((byte)2);
        validation.PendingLevels.ShouldBe((byte)1);
        validation.MaxLevel.ShouldBe(2);
    }

    [Test]
    public void IsValid_UpgradePendingOnTwoHexagons_YieldsUpgradeResearchedOnMultipleHexagons()
    {
        // Arrange: dots on both research hexagons, the same upgrade pending on both behind the engine's back.
        var state = new GameState(_richSettings)
            .AfterTurn(MoveDotsToCenter(1));
        var player = state.PlayerStates["Player01"] with
        {
            Researches = ImmutableDictionary<Hexagon, Research>.Empty
                .Add(_start, new Research(Upgrade.TriangleExponent, 5))
                .Add(_center, new Research(Upgrade.TriangleExponent, 5))
        };
        state = state with { PlayerStates = state.PlayerStates.SetItem("Player01", player) };

        // Act
        var validations = StateValidator.Validate(state).ToList();

        // Assert
        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<UpgradeInResearchOnMultipleHexagons>();
        validation.PlayerId.ShouldBe("Player01");
        validation.Upgrade.ShouldBe(Upgrade.TriangleExponent);
        validation.PendingCount.ShouldBe((byte)2);
    }

    [Test]
    public void IsValid_PendingResearchOnHexagonWithoutTheUpgrade_YieldsUpgradeNotResearchableOnHexagon()
    {
        // Arrange: Player02 holds dots on its start, which offers no upgrade.
        var state = new GameState(_richSettings);
        var player = state.PlayerStates["Player02"] with
        {
            Researches = ImmutableDictionary<Hexagon, Research>.Empty.Add(_opponentStart, new Research(Upgrade.TriangleExponent, 2))
        };
        state = state with { PlayerStates = state.PlayerStates.SetItem("Player02", player) };

        // Act
        var validations = StateValidator.Validate(state).ToList();

        // Assert
        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<UpgradeNotResearchableOnHexagon>();
        validation.PlayerId.ShouldBe("Player02");
        validation.Hexagon.ShouldBe(_opponentStart);
    }

    [Test]
    public void IsValid_PendingResearchWithoutADot_YieldsUpgradeRequiresDot()
    {
        // Arrange: the center offers the upgrade, but no dot stands there.
        var state = new GameState(_richSettings);
        var player = state.PlayerStates["Player01"] with
        {
            Researches = ImmutableDictionary<Hexagon, Research>.Empty.Add(_center, new Research(Upgrade.TriangleExponent, 2))
        };
        state = state with { PlayerStates = state.PlayerStates.SetItem("Player01", player) };

        // Act
        var validations = StateValidator.Validate(state).ToList();

        // Assert
        var validation = validations.ShouldHaveSingleItem().Value.ShouldBeOfType<ResearchRequiresDot>();
        validation.PlayerId.ShouldBe("Player01");
        validation.Hexagon.ShouldBe(_center);
    }
}
