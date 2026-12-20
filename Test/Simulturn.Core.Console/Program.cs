using Simulturn.Core.Console;
using Simulturn.Core.Helper;
using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.State;
using Simulturn.Core.Setup;
using System.Collections.Immutable;

Console.WriteLine("Hello, Simulturn World!");

// Two players on opposite sides of a 7 hexagon disc, all matter at home, research in the center.
OpenTurn open = Game.Open(Game.Start(DefaultSettings.Create(MapGeneratorOptions.Open with
{
    Radius = 1,
    HexagonMatter = 0,
    StartHexagonMatter = 10000
})));
GameState gameState = open.State;
string stateString = Printer.PrintState(gameState, Printer.GetFullInfo);
File.WriteAllText($"Turn{gameState.Turn}.svg", stateString);
File.WriteAllText($"CurrentTurn.svg", stateString);
while (!Standing.Of(gameState).IsGameOver)
{
    Console.WriteLine($"Turn {gameState.Turn}: Please add commands for the next turn in CSV format and press any key to continue.");
    Console.ReadKey();
    // A player without a file gives no orders. Whoever is refused corrects its file; the others have submitted.
    foreach (string player in Game.Awaited(open))
    {
        string[] lines = File.Exists($"{player}.csv") ? File.ReadAllLines($"{player}.csv") : [];
        Dictionary<Hexagon, Command> playerCommands = [];
        for (int i = 1; i < lines.Length; i++)
        {
            var commandArgs = lines[i].Split(',');
            if (commandArgs.Length < 2 || !short.TryParse(commandArgs[0], out short x) || !short.TryParse(commandArgs[1], out short y))
            {
                continue;
            }
            Hexagon hexagon = new Hexagon(x, y);
            Army army = new Army()
            {
                Dot = commandArgs[4].ToShort(),
                Triangle = commandArgs[5].ToShort(),
                Circle = commandArgs[6].ToShort(),
                Square = commandArgs[7].ToShort(),
            };

            Compound construction = new()
            {
                Axis = commandArgs[8].ToShort(),
                Plane = commandArgs[9].ToShort(),
                Pyramid = commandArgs[10].ToShort(),
                Dome = commandArgs[11].ToShort(),
                Cube = commandArgs[12].ToShort()
            };

            Army training = Army.Empty;
            MovementOrder[] movements = [];
            if (short.TryParse(commandArgs[2], out short destinationX) && short.TryParse(commandArgs[3], out short destinationY))
            {
                Hexagon destination = new Hexagon(destinationX, destinationY);
                movements = [new MovementOrder()
                {
                    Destination = destination,
                    Army = army
                }];
            }
            else
            {
                training = army;
            }

            Command command = new Command()
            {
                Training = training,
                Construction = construction,
                Movements = movements.ToImmutableArray(),
            };

            if (playerCommands.TryGetValue(hexagon, out var existingCommand))
            {
                command = existingCommand with
                {
                    Training = existingCommand.Training + training,
                    Construction = existingCommand.Construction + construction,
                    Movements = existingCommand.Movements.AddRange(movements)
                };
            }
            playerCommands[hexagon] = command;
        }

        SubmissionResult submission = Game.Submit(open, player, gameState.Turn, playerCommands);
        open = submission.Turn;
        if (submission.Answer.Value is Refused refused)
        {
            Console.WriteLine($"{player}: {string.Join(", ", refused.Validations)}");
        }
    }
    if (open.State.Turn == gameState.Turn)
    {
        continue;
    }
    gameState = open.State;
    stateString = Printer.PrintState(gameState, Printer.GetFullInfo);
    File.WriteAllText($"Turn{gameState.Turn}.svg", stateString);
    File.WriteAllText($"CurrentTurn.svg", stateString);
}

