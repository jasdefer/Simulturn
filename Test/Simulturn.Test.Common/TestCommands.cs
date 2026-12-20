using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;

namespace Simulturn.Test.Common;

/// <summary>
/// Builds the commands of all players for one turn from a flat list, one entry per player and hexagon.
/// </summary>
public static class TestCommands
{
    extension(IEnumerable<(string PlayerId, Hexagon Origin, Hexagon Destination, Army Army)> movements)
    {
        public Dictionary<string, Dictionary<Hexagon, Command>> MovementsToDictionary()
        {
            return movements.GroupBy(x => x.PlayerId)
                .ToDictionary(
                    group => group.Key,
                    group => group.ToDictionary(
                        x => x.Origin,
                        x => new Command
                        {
                            Movements = [new MovementOrder()
                            {
                                Destination = x.Destination,
                                Army = x.Army
                            }]
                        }));
        }
    }

    extension(IEnumerable<(string PlayerId, Hexagon Hexagon, Command Command)> commands)
    {
        public Dictionary<string, Dictionary<Hexagon, Command>> CommandsToDictionary()
        {
            return commands.GroupBy(x => x.PlayerId)
                .ToDictionary(
                    group => group.Key,
                    group => group.ToDictionary(
                        x => x.Hexagon,
                        x => x.Command));
        }
    }
}
