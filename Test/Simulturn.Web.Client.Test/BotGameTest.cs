using System.Collections.Immutable;
using Shouldly;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Sample;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.Test;

public sealed class BotGameTest
{
    private static readonly string[] _bots = ["rules", "random"];

    [Test]
    public async Task Start_AtTheFirstTurn_IsOneSheetWithoutOrders()
    {
        BotGame game = await Start(takeOverTurn: 0);

        PlayerSheet sheet = game.Sheets.ShouldHaveSingleItem();
        sheet.View.Turn.ShouldBe((ushort)0);
        sheet.View.PlayerId.ShouldBe("Player01");
        sheet.Commands.ShouldBeEmpty();
    }

    /// <summary>
    /// The bots play up to the turn to take over at as they do in a game of their own, so the same address shows
    /// the same turns whether somebody plays on or only leafs through.
    /// </summary>
    [Test]
    public async Task Start_AtALaterTurn_IsTheGameOfTheBotsUpToIt()
    {
        ImmutableArray<PlayerSheet> sample = (await SampleGame.Play(MapGeneratorOptions.Guarded, _bots, new ManualTime())).Sheets("Player01");

        BotGame game = await Start(takeOverTurn: 20);

        game.Sheets.Length.ShouldBe(21);
        game.Sheets[^1].Commands.ShouldBeEmpty();
        for (int turn = 0; turn < 20; turn++)
        {
            Orders(game.Sheets[turn]).ShouldBe(Orders(sample[turn]), $"turn {turn}");
        }
        game.Sheets[20].View.PlayerState.Matter.ShouldBe(sample[20].View.PlayerState.Matter);
    }

    [Test]
    public async Task Start_AfterTheEnd_IsTheWholeGameAndOver()
    {
        SampleGame sample = await SampleGame.Play(MapGeneratorOptions.Guarded, _bots, new ManualTime());

        BotGame game = await Start(takeOverTurn: sample.LastTurn + 10);

        game.Sheets.Length.ShouldBe(sample.Turns.Length);
        TakesOrders(game).ShouldBeFalse();
        await Should.ThrowAsync<InvalidOperationException>(game.HandIn);
    }

    /// <summary>
    /// Two bots that do nothing would play on forever: the match ends undecided at the same turn as the
    /// sample game, and the player goes on from there.
    /// </summary>
    [Test]
    public async Task Start_AfterAStall_OpensTheTurnTheBotsStoppedAt()
    {
        string[] idle = ["idle", "idle"];
        SampleGame sample = await SampleGame.Play(MapGeneratorOptions.Guarded, idle, new ManualTime());

        BotGame game = await BotGame.Start(MapGeneratorOptions.Guarded, idle, sample.LastTurn + 100, new ManualTime());

        game.Sheets.Length.ShouldBe(sample.Turns.Length);
        TakesOrders(game).ShouldBeTrue();
        await game.HandIn();
        game.Sheets.Length.ShouldBe(sample.Turns.Length + 1);
    }

    [Test]
    public async Task HandIn_KeepsTheOrdersOnTheirSheetAndOpensTheNextTurn()
    {
        BotGame game = await Start(takeOverTurn: 0);
        PlayerSheet sheet = game.Sheets[^1];
        Hexagon home = sheet.View.PlayerState.Compounds.Keys.Single();
        game.Enter(Ordering.Order(sheet, home, Unit.Dot).Sheet);

        await game.HandIn();

        game.Sheets.Length.ShouldBe(2);
        game.Sheets[0].Commands[home].Training.Dot.ShouldBe((short)1);
        game.Sheets[1].View.Turn.ShouldBe((ushort)1);
        game.Sheets[1].Commands.ShouldBeEmpty();
        // A dot takes one turn.
        game.Sheets[1].View.PlayerState.Armies[home].Dot.ShouldBe((short)(sheet.View.PlayerState.Armies[home].Dot + 1));
    }

    /// <summary>
    /// However long the bots take: what is handed in is final, and the time of the player does not go on.
    /// </summary>
    [Test]
    public async Task HandIn_UntilTheBotsHaveAnswered_TakesNothingMoreAndStopsTheTime()
    {
        ManualTime time = new();
        BotGame game = await BotGame.Start(MapGeneratorOptions.Guarded, _bots, 0, time);
        time.Pass(TimeSpan.FromSeconds(7));
        time.HoldsWaits = true;

        Task answer = game.HandIn();
        time.Pass(TimeSpan.FromMinutes(1));

        game.IsHandedIn.ShouldBeTrue();
        game.Sheets.Length.ShouldBe(1);
        game.Time.ShouldBe(TimeSpan.FromSeconds(7));
        Should.Throw<InvalidOperationException>(() => game.Enter(game.Sheets[^1]));
        await Should.ThrowAsync<InvalidOperationException>(game.HandIn);

        time.EndWaits();
        await answer;

        game.IsHandedIn.ShouldBeFalse();
        game.Sheets.Length.ShouldBe(2);
        game.Time.ShouldBe(TimeSpan.Zero);
        game.Enter(game.Sheets[^1]);
    }

    /// <summary>
    /// What is on a sheet can always be handed in, up to the end of the game: nothing is refused.
    /// </summary>
    [Test]
    [MethodDataSource(typeof(MapCases), nameof(MapCases.MapTypes))]
    public async Task HandIn_TurnAfterTurn_LeadsToTheEndOfTheGame(MapType map)
    {
        BotGame game = await BotGame.Start(MapGeneratorOptions.Of(map), ["random", "rules"], 0, new ManualTime());
        var player = BotCatalog.Find("random").Create(7);

        while (TakesOrders(game) && game.Sheets.Length < 400)
        {
            PlayerSheet sheet = game.Sheets[^1];
            game.Enter(sheet with { Commands = player.GetCommands(sheet.View).ToImmutableDictionary() });
            await game.HandIn();
        }

        TakesOrders(game).ShouldBeFalse($"after {game.Sheets.Length} turns");
        game.Sheets.Select(sheet => (int)sheet.View.Turn).ShouldBe(Enumerable.Range(0, game.Sheets.Length));
    }

    /// <summary>
    /// With more than two players the game goes on when the one at the table is defeated.
    /// </summary>
    [Test]
    public async Task HandIn_OfADefeatedPlayer_LetsTheOthersPlayOn()
    {
        MapGeneratorOptions map = MapGeneratorOptions.HomeOnly with { PlayerIds = Maps.PlayerIds(3) };
        ManualTime time = new();
        BotGame game = await BotGame.Start(map, ["idle", "rules", "rules"], 0, time);
        while (TakesOrders(game))
        {
            await game.HandIn();
        }
        int defeated = game.Sheets.Length - 1;
        game.Sheets[^1].View.Standing.IsGameOver.ShouldBeFalse();

        for (int turn = 0; turn < 5; turn++)
        {
            await game.HandIn();
        }

        game.Sheets.Length.ShouldBe(defeated + 6);
        game.Sheets[^1].View.Turn.ShouldBe((ushort)(defeated + 5));
        time.Pass(TimeSpan.FromSeconds(3));
        game.Time.ShouldBe(TimeSpan.FromSeconds(3));
    }

    [Test]
    public async Task Time_StartsAnewWithEveryTurn()
    {
        ManualTime time = new();
        BotGame game = await BotGame.Start(MapGeneratorOptions.Guarded, _bots, 3, time);
        game.Time.ShouldBe(TimeSpan.Zero);

        time.Pass(TimeSpan.FromSeconds(102));
        game.Time.ShouldBe(TimeSpan.FromSeconds(102));

        await game.HandIn();
        game.Time.ShouldBe(TimeSpan.Zero);
    }

    [Test]
    public async Task Time_StandsStillOnceTheGameIsOver()
    {
        // A player who orders nothing loses against the rule bot.
        ManualTime time = new();
        BotGame game = await BotGame.Start(MapGeneratorOptions.Expansions, ["idle", "rules"], 0, time);
        while (TakesOrders(game))
        {
            time.Pass(TimeSpan.FromSeconds(7));
            await game.HandIn();
        }

        time.Pass(TimeSpan.FromHours(1));

        game.Time.ShouldBe(TimeSpan.FromSeconds(7));
    }

    [Test]
    public async Task Time_OfAGameTheBotsHaveEnded_IsZero()
    {
        ManualTime time = new();
        BotGame game = await BotGame.Start(MapGeneratorOptions.Expansions, ["idle", "rules"], 900, time);
        TakesOrders(game).ShouldBeFalse();

        time.Pass(TimeSpan.FromHours(1));

        game.Time.ShouldBe(TimeSpan.Zero);
    }

    private static Task<BotGame> Start(int takeOverTurn) => BotGame.Start(MapGeneratorOptions.Guarded, _bots, takeOverTurn, new ManualTime());

    private static bool TakesOrders(BotGame game) => game.Sheets[^1].View.Standing.TakesOrders("Player01");

    // The commands of a sheet in an order of their own: a dictionary has none.
    private static string Orders(PlayerSheet sheet)
    {
        return string.Join("; ", sheet.Commands.OrderBy(command => command.Key).Select(command => $"{command.Key}: {command.Value}"));
    }
}
