using System.Reflection;

namespace PigeMot.Web;

/// <summary>The version shown at the bottom of every page.</summary>
public static class AppVersion
{
    private const int CommitLength = 5;

    public static string Display { get; } = Format(
        typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    /// <summary>Shortens "1.2.0+commit" to the first characters of the commit. A local Docker build has no commit.</summary>
    public static string Format(string? informational)
    {
        var parts = (informational ?? "0.0.0").Split('+', 2);
        return parts.Length == 2 && parts[1].Length >= CommitLength
            ? $"v{parts[0]}+{parts[1][..CommitLength]}"
            : $"v{parts[0]}";
    }
}
