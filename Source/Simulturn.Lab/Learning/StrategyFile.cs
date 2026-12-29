using System.Globalization;
using System.Text;
using Simulturn.Bots.Catalog.Search;

namespace Simulturn.Lab.Learning;

/// <summary>
/// Writes learned strategies as the C# file the bots are built with. So they need no file at run
/// time, which a bot in the browser does not have.
/// </summary>
public static class StrategyFile
{
    public static string Render(IReadOnlyList<(string Name, Strategy Strategy)> strategies)
    {
        StringBuilder text = new();
        Line("namespace Simulturn.Bots.Catalog.Search;");
        Line("");
        Line("// Written by the study `learn` of the lab, not by hand.");
        Line("public static partial class LearnedStrategies");
        Line("{");
        for (int i = 0; i < strategies.Count; i++)
        {
            (string name, Strategy strategy) = strategies[i];
            if (i > 0)
            {
                Line("");
            }
            Line($"    public static Strategy {name} {{ get; }} = new()");
            Line("    {");
            for (int j = 0; j < StrategyNumbers.All.Length; j++)
            {
                StrategyNumber number = StrategyNumbers.All[j];
                string value = number.Read(strategy).ToString("0.###", CultureInfo.InvariantCulture);
                Line($"        {number.Name} = {value}{(j < StrategyNumbers.All.Length - 1 ? "," : "")}");
            }
            Line("    };");
        }
        Line("}");
        return text.ToString();

        // The line ends of the repository, whatever the system.
        void Line(string line) => text.Append(line).Append("\r\n");
    }
}
