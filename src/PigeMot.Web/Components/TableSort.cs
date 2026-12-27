namespace PigeMot.Web.Components;

/// <param name="Key">What the column sorts on, or null when the row has no value.</param>
public record TableColumn<TRow>(string Title, Func<TRow, IComparable?> Key, Func<TRow, string> Text, Func<TRow, string>? Link = null);

public static class TableSort
{
    /// <summary>Sorts the rows. Those without a value come last in both directions.</summary>
    public static IEnumerable<TRow> By<TRow>(IEnumerable<TRow> rows, Func<TRow, IComparable?> key, bool descending)
    {
        var withValueFirst = rows.OrderBy(row => key(row) is null);
        return descending ? withValueFirst.ThenByDescending(key) : withValueFirst.ThenBy(key);
    }
}
