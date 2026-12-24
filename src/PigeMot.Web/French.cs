using System.Globalization;

namespace PigeMot.Web;

public static class French
{
    public static CultureInfo Culture { get; } = new("fr-CA");

    /// <summary>For example "24 décembre 2026".</summary>
    public static string LongDate(DateOnly date) => date.ToString("d MMMM yyyy", Culture);
}
