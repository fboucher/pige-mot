using System.Reflection;

namespace PigeMot.Web.Game;

/// <summary>A common noun of the word list, with the letters of its tiles.</summary>
public record ListedWord(string Word, string Letters);

/// <summary>The common French nouns of tools/wordlist, most frequent first.</summary>
public static class WordList
{
    public static IReadOnlyList<ListedWord> All { get; } = Load();

    private static List<ListedWord> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("candidates.csv")!;
        using var reader = new StreamReader(stream);
        reader.ReadLine();
        var words = new List<ListedWord>();
        while (reader.ReadLine() is { } line)
        {
            // Only the last column, which is not used here, can hold a comma.
            var columns = line.Split(',');
            words.Add(new(columns[0], columns[1]));
        }
        return words;
    }
}
