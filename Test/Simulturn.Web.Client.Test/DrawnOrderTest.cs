using System.Text.RegularExpressions;
using Shouldly;

namespace Simulturn.Web.Client.Test;

/// <summary>
/// The pen finds what it draws by the names in <c>data-pen</c>. A name that only one side knows is a
/// movement that is silently missing.
/// </summary>
public sealed partial class DrawnOrderTest
{
    [Test]
    public void EveryName_IsKnownToThePageAndToTheScript()
    {
        string script = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "drawn-order.js"));
        string[] components = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "components"), "*.razor", SearchOption.AllDirectories);

        string[] looked = [.. ScriptName().Matches(script).Select(match => match.Groups[1].Value).Distinct().Order()];
        string[] given = [.. components.SelectMany(file => PageAttribute().Matches(File.ReadAllText(file)))
            .SelectMany(attribute => attribute.Groups["name"].Captures).Select(name => name.Value).Distinct().Order()];

        looked.ShouldNotBeEmpty();
        given.ShouldBe(looked);
    }

    [GeneratedRegex("""\[data-pen="([a-z-]+)"\]""")]
    private static partial Regex ScriptName();

    // Either the name itself or an expression with the name in quotes: data-pen="ring", data-pen="@(coming ? "sign" : null)".
    [GeneratedRegex("""data-pen="(?:(?<name>[a-z-]+)"|@\((?:[^)"]*"(?<name>[a-z-]+)")+)""")]
    private static partial Regex PageAttribute();
}
