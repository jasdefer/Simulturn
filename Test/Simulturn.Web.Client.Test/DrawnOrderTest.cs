using System.Text.RegularExpressions;
using Shouldly;

namespace Simulturn.Web.Client.Test;

/// <summary>
/// The pen finds what it draws by the names in <c>data-pen</c>, and the stylesheet moves it by the names
/// in <c>data-moves</c>. A name that only one side knows is a movement that is silently missing.
/// </summary>
public sealed partial class DrawnOrderTest
{
    [Test]
    public void EveryName_IsKnownToThePageAndToTheScript()
    {
        string script = Read("drawn-order.js");
        string[] components = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "components"), "*.razor", SearchOption.AllDirectories);

        string[] looked = Names(ScriptName(), script);
        string[] given = [.. components.SelectMany(file => PageAttribute().Matches(File.ReadAllText(file)))
            .SelectMany(attribute => attribute.Groups["name"].Captures).Select(name => name.Value).Distinct().Order()];

        looked.ShouldNotBeEmpty();
        given.ShouldBe(looked);
    }

    [Test]
    public void EveryMovement_IsKnownToTheScriptAndToTheStylesheet()
    {
        string[] moved = Names(ScriptMovement(), Read("drawn-order.js"));
        string[] styled = Names(StyledMovement(), Read("style.css"));

        moved.ShouldNotBeEmpty();
        styled.ShouldBe(moved);
    }

    private static string Read(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file));

    private static string[] Names(Regex name, string text) => [.. name.Matches(text).Select(match => match.Groups[1].Value).Distinct().Order()];

    [GeneratedRegex("""\[data-pen="([a-z-]+)"\]""")]
    private static partial Regex ScriptName();

    // What the script moves: move(element, 'written'), leave(copy, 'fades').
    [GeneratedRegex("""\b(?:move|leave)\([^'\n]*'([a-z-]+)'""")]
    private static partial Regex ScriptMovement();

    [GeneratedRegex("""\[data-moves="([a-z-]+)"\]""")]
    private static partial Regex StyledMovement();

    // Either the name itself or an expression with the name in quotes: data-pen="ring", data-pen="@(coming ? "sign" : null)".
    [GeneratedRegex("""data-pen="(?:(?<name>[a-z-]+)"|@\((?:[^)"]*"(?<name>[a-z-]+)")+)""")]
    private static partial Regex PageAttribute();
}
