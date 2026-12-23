using Simulturn.Core.Rules.Model;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// The name of an upgrade as it is written on a slip.
/// </summary>
public static class UpgradeName
{
    /// <summary>
    /// The words of the enum value, the first one capitalized: "Triangle structure damage".
    /// </summary>
    public static string Of(Upgrade upgrade)
    {
        string name = upgrade.ToString();
        return name[0] + string.Concat(name.Skip(1).Select(letter => char.IsUpper(letter) ? $" {char.ToLowerInvariant(letter)}" : letter.ToString()));
    }
}
