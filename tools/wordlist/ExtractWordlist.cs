using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

const string LexiqueUrl = "https://www.lexique.org/databases/Lexique383/Lexique383.tsv";

var scriptDir = GetScriptDirectory();
var options = ParseArgs(args, scriptDir);
if (options is null)
{
    return 0;
}

if (!File.Exists(options.SourcePath))
{
    if (options.NoDownload)
    {
        Console.Error.WriteLine($"Error: Source file not found at '{options.SourcePath}' and --no-download was specified.");
        return 1;
    }

    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(options.SourcePath))!);
    Console.WriteLine($"Downloading Lexique 3.83 from {LexiqueUrl}...");
    await DownloadFileAsync(LexiqueUrl, options.SourcePath);
}

var sha256 = await ComputeSha256Async(options.SourcePath);
if (!string.IsNullOrWhiteSpace(options.Sha256FilePath))
{
    var shaDir = Path.GetDirectoryName(Path.GetFullPath(options.Sha256FilePath));
    if (!string.IsNullOrEmpty(shaDir))
    {
        Directory.CreateDirectory(shaDir);
    }

    var fileName = Path.GetFileName(options.SourcePath);
    await File.WriteAllTextAsync(
        options.Sha256FilePath,
        $"{sha256}  {fileName}\n",
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
}

if (!File.Exists(options.LigaturesPath))
{
    Console.Error.WriteLine($"Error: Ligature classification file not found at '{options.LigaturesPath}'.");
    return 1;
}

var ligatures = LoadLigatures(options.LigaturesPath);
var exclusions = LoadExclusions(options.ExclusionsPath);
var preservedReviews = LoadPreservedReviews(options.OutputPath);

var merged = ParseLexique(options.SourcePath);

var unclassified = new SortedSet<string>(StringComparer.Ordinal);
var candidates = new List<CandidateRow>();

foreach (var entry in merged.Values)
{
    if (entry.Frequency < options.Threshold)
    {
        continue;
    }

    var initialTiles = ToTileForm(entry.RawWord);
    if (!IsValidTileForm(initialTiles))
    {
        continue;
    }

    var displayWord = entry.RawWord;
    if (ContainsLigatureDigraph(entry.RawWord))
    {
        var key = entry.RawWord.ToLowerInvariant();
        if (!ligatures.TryGetValue(key, out var reviewed))
        {
            unclassified.Add(entry.RawWord);
            continue;
        }

        displayWord = reviewed;
    }

    var tiles = ToTileForm(displayWord);
    if (!IsValidTileForm(tiles))
    {
        continue;
    }

    if (IsExcluded(exclusions, displayWord, entry.RawWord, tiles))
    {
        continue;
    }

    preservedReviews.TryGetValue(displayWord, out var review);
    candidates.Add(new CandidateRow(
        Word: displayWord,
        Tiles: tiles,
        Length: tiles.Length,
        Gender: string.Join("/", entry.Genders),
        Frequency: entry.Frequency,
        Homographs: entry.Homographs,
        MultipleMeanings: review.MultipleMeanings ?? string.Empty,
        Notes: review.Notes ?? string.Empty));
}

if (unclassified.Count > 0)
{
    Console.Error.WriteLine("Error: Unclassified word(s) containing 'oe' or 'ae' found.");
    Console.Error.WriteLine($"Add each word to '{options.LigaturesPath}' with its reviewed display spelling:");
    foreach (var word in unclassified)
    {
        Console.Error.WriteLine($"  - {word}");
    }

    return 1;
}

candidates.Sort((a, b) =>
{
    var freqCmp = b.Frequency.CompareTo(a.Frequency);
    return freqCmp != 0 ? freqCmp : StringComparer.Ordinal.Compare(a.Word, b.Word);
});

WriteCandidatesCsv(options.OutputPath, candidates);

Console.WriteLine($"Source SHA-256: {sha256}");
Console.WriteLine($"Threshold: {options.Threshold.ToString(CultureInfo.InvariantCulture)} per million");
Console.WriteLine($"Candidates written: {candidates.Count} -> {options.OutputPath}");
return 0;

static string GetScriptDirectory([CallerFilePath] string callerPath = "")
    => Path.GetDirectoryName(Path.GetFullPath(callerPath))!;

static Options? ParseArgs(string[] args, string scriptDir)
{
    decimal threshold = 5m;
    var sourcePath = Path.Combine(scriptDir, ".cache", "Lexique383.tsv");
    var outputPath = Path.Combine(scriptDir, "candidates.csv");
    var ligaturesPath = Path.Combine(scriptDir, "ligatures.csv");
    var exclusionsPath = Path.Combine(scriptDir, "exclusions.txt");
    string? sha256FilePath = Path.Combine(scriptDir, "source.sha256");
    var noDownload = false;

    for (var i = 0; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "-h":
            case "--help":
                PrintHelp();
                return null;
            case "--threshold":
                threshold = decimal.Parse(RequireValue(args, ref i, "--threshold"), CultureInfo.InvariantCulture);
                break;
            case "--source":
                sourcePath = RequireValue(args, ref i, "--source");
                break;
            case "--output":
                outputPath = RequireValue(args, ref i, "--output");
                break;
            case "--ligatures":
                ligaturesPath = RequireValue(args, ref i, "--ligatures");
                break;
            case "--exclusions":
                exclusionsPath = RequireValue(args, ref i, "--exclusions");
                break;
            case "--sha256-file":
                sha256FilePath = RequireValue(args, ref i, "--sha256-file");
                break;
            case "--no-sha256-file":
                sha256FilePath = null;
                break;
            case "--no-download":
                noDownload = true;
                break;
            default:
                throw new ArgumentException($"Unknown argument: {args[i]}");
        }
    }

    return new Options(threshold, sourcePath, outputPath, ligaturesPath, exclusionsPath, sha256FilePath, noDownload);
}

static string RequireValue(string[] args, ref int index, string name)
{
    if (index + 1 >= args.Length)
    {
        throw new ArgumentException($"Missing value for {name}.");
    }

    return args[++index];
}

static void PrintHelp()
{
    Console.WriteLine("""
        Usage: dotnet run tools/wordlist/ExtractWordlist.cs -- [options]

        Options:
          --threshold <value>    Minimum frequency per million (default: 5)
          --source <path>        Path to Lexique383.tsv (default: tools/wordlist/.cache/Lexique383.tsv)
          --output <path>        Output CSV path (default: tools/wordlist/candidates.csv)
          --ligatures <path>     Reviewed oe/ae ligature CSV (default: tools/wordlist/ligatures.csv)
          --exclusions <path>    Optional exclusion list (default: tools/wordlist/exclusions.txt)
          --sha256-file <path>   File to record source SHA-256 (default: tools/wordlist/source.sha256)
          --no-sha256-file       Do not write the SHA-256 file
          --no-download          Fail if --source is missing instead of downloading
          -h, --help             Show this help message
        """);
}

static async Task DownloadFileAsync(string url, string destinationPath)
{
    using var http = new HttpClient();
    http.DefaultRequestHeaders.UserAgent.ParseAdd("pige-mot-wordlist-extractor/1.0");
    using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
    response.EnsureSuccessStatusCode();

    var tempPath = destinationPath + ".tmp";
    await using (var remote = await response.Content.ReadAsStreamAsync())
    await using (var local = File.Create(tempPath))
    {
        await remote.CopyToAsync(local);
    }

    File.Move(tempPath, destinationPath, overwrite: true);
}

static async Task<string> ComputeSha256Async(string path)
{
    await using var stream = File.OpenRead(path);
    var hash = await SHA256.HashDataAsync(stream);
    return Convert.ToHexStringLower(hash);
}

static Dictionary<string, string> LoadLigatures(string path)
{
    var map = new Dictionary<string, string>(StringComparer.Ordinal);
    using var reader = new StreamReader(path, Encoding.UTF8);
    string? line;
    var headerSkipped = false;
    while ((line = reader.ReadLine()) is not null)
    {
        var trimmed = line.Trim();
        if (trimmed.Length == 0 || trimmed.StartsWith('#'))
        {
            continue;
        }

        if (!headerSkipped && trimmed.Equals("raw,display", StringComparison.OrdinalIgnoreCase))
        {
            headerSkipped = true;
            continue;
        }

        var fields = ParseCsvLine(trimmed);
        if (fields.Count < 2)
        {
            throw new FormatException($"Invalid ligature entry in '{path}': '{line}'");
        }

        map[fields[0].Trim().ToLowerInvariant()] = fields[1].Trim();
    }

    return map;
}

static HashSet<string> LoadExclusions(string path)
{
    var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    if (!File.Exists(path))
    {
        return set;
    }

    foreach (var line in File.ReadLines(path, Encoding.UTF8))
    {
        var trimmed = line.Trim();
        if (trimmed.Length == 0 || trimmed.StartsWith('#'))
        {
            continue;
        }

        set.Add(trimmed);
    }

    return set;
}

static bool IsExcluded(HashSet<string> exclusions, string displayWord, string rawWord, string tiles)
    => exclusions.Count > 0 &&
       (exclusions.Contains(displayWord) || exclusions.Contains(rawWord) || exclusions.Contains(tiles));

static Dictionary<string, (string MultipleMeanings, string Notes)> LoadPreservedReviews(string path)
{
    var reviews = new Dictionary<string, (string MultipleMeanings, string Notes)>(StringComparer.Ordinal);
    if (!File.Exists(path))
    {
        return reviews;
    }

    var content = File.ReadAllText(path, Encoding.UTF8);
    var rows = ParseCsv(content);
    if (rows.Count == 0)
    {
        return reviews;
    }

    var header = rows[0];
    var wordIdx = header.FindIndex(c => c.Equals("word", StringComparison.OrdinalIgnoreCase));
    var mmIdx = header.FindIndex(c => c.Equals("multiple_meanings", StringComparison.OrdinalIgnoreCase));
    var notesIdx = header.FindIndex(c => c.Equals("notes", StringComparison.OrdinalIgnoreCase));

    if (wordIdx < 0)
    {
        return reviews;
    }

    for (var i = 1; i < rows.Count; i++)
    {
        var row = rows[i];
        if (wordIdx >= row.Count)
        {
            continue;
        }

        var word = row[wordIdx];
        if (string.IsNullOrEmpty(word))
        {
            continue;
        }

        var mm = mmIdx >= 0 && mmIdx < row.Count ? row[mmIdx] : string.Empty;
        var notes = notesIdx >= 0 && notesIdx < row.Count ? row[notesIdx] : string.Empty;
        if (!string.IsNullOrEmpty(mm) || !string.IsNullOrEmpty(notes))
        {
            reviews[word] = (mm, notes);
        }
    }

    return reviews;
}

static Dictionary<string, MergedWord> ParseLexique(string sourcePath)
{
    var merged = new Dictionary<string, MergedWord>(StringComparer.Ordinal);
    using var reader = new StreamReader(sourcePath, Encoding.UTF8);
    var headerLine = reader.ReadLine() ?? throw new InvalidDataException("Lexique TSV file is empty.");
    var headers = headerLine.Split('\t');

    var orthoIdx = RequireColumn(headers, "ortho");
    var cgramIdx = RequireColumn(headers, "cgram");
    var islemIdx = RequireColumn(headers, "islem");
    var genreIdx = RequireColumn(headers, "genre");
    var freqFilmsIdx = RequireColumn(headers, "freqlemfilms2");
    var freqLivresIdx = RequireColumn(headers, "freqlemlivres");
    var nbHomogrIdx = RequireColumn(headers, "nbhomogr");

    string? line;
    while ((line = reader.ReadLine()) is not null)
    {
        if (line.Length == 0)
        {
            continue;
        }

        var cols = line.Split('\t');
        if (cols.Length <= Math.Max(islemIdx, Math.Max(nbHomogrIdx, freqLivresIdx)))
        {
            continue;
        }

        if (!cols[cgramIdx].Equals("NOM", StringComparison.Ordinal) ||
            !cols[islemIdx].Equals("1", StringComparison.Ordinal))
        {
            continue;
        }

        var word = cols[orthoIdx];
        var genre = cols[genreIdx].Trim();
        var freqFilms = ParseDecimalOrZero(cols[freqFilmsIdx]);
        var freqLivres = ParseDecimalOrZero(cols[freqLivresIdx]);
        var freq = Math.Max(freqFilms, freqLivres);
        var homographs = ParseIntOrZero(cols[nbHomogrIdx]);

        if (!merged.TryGetValue(word, out var entry))
        {
            entry = new MergedWord(word);
            merged[word] = entry;
        }

        if (!string.IsNullOrEmpty(genre))
        {
            entry.Genders.Add(genre);
        }

        if (freq > entry.Frequency)
        {
            entry.Frequency = freq;
        }

        if (homographs > entry.Homographs)
        {
            entry.Homographs = homographs;
        }
    }

    return merged;
}

static int RequireColumn(string[] headers, string name)
{
    var idx = Array.IndexOf(headers, name);
    if (idx < 0)
    {
        throw new InvalidDataException($"Required column '{name}' not found in Lexique TSV header.");
    }

    return idx;
}

static decimal ParseDecimalOrZero(string value)
    => decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0m;

static int ParseIntOrZero(string value)
    => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;

static bool ContainsLigatureDigraph(string word)
    => word.Contains("oe", StringComparison.OrdinalIgnoreCase) ||
       word.Contains("ae", StringComparison.OrdinalIgnoreCase);

static string ToTileForm(string word)
{
    var expanded = word
        .Replace("œ", "oe", StringComparison.Ordinal)
        .Replace("Œ", "OE", StringComparison.Ordinal)
        .Replace("æ", "ae", StringComparison.Ordinal)
        .Replace("Æ", "AE", StringComparison.Ordinal);

    var decomposed = expanded.Normalize(NormalizationForm.FormD);
    var sb = new StringBuilder(decomposed.Length);
    foreach (var ch in decomposed)
    {
        if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
        {
            sb.Append(char.ToUpperInvariant(ch));
        }
    }

    return sb.ToString();
}

static bool IsValidTileForm(string tiles)
{
    if (tiles.Length < 3 || tiles.Length > 8)
    {
        return false;
    }

    foreach (var ch in tiles)
    {
        if (ch is < 'A' or > 'Z')
        {
            return false;
        }
    }

    return true;
}

static void WriteCandidatesCsv(string outputPath, List<CandidateRow> rows)
{
    var dir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
    if (!string.IsNullOrEmpty(dir))
    {
        Directory.CreateDirectory(dir);
    }

    using var writer = new StreamWriter(outputPath, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
    {
        NewLine = "\n"
    };

    writer.WriteLine("word,tiles,length,gender,frequency,homographs,multiple_meanings,notes");
    foreach (var row in rows)
    {
        writer.Write(EscapeCsv(row.Word));
        writer.Write(',');
        writer.Write(EscapeCsv(row.Tiles));
        writer.Write(',');
        writer.Write(row.Length.ToString(CultureInfo.InvariantCulture));
        writer.Write(',');
        writer.Write(EscapeCsv(row.Gender));
        writer.Write(',');
        writer.Write(row.Frequency.ToString("0.00", CultureInfo.InvariantCulture));
        writer.Write(',');
        writer.Write(row.Homographs.ToString(CultureInfo.InvariantCulture));
        writer.Write(',');
        writer.Write(EscapeCsv(row.MultipleMeanings));
        writer.Write(',');
        writer.WriteLine(EscapeCsv(row.Notes));
    }
}

static string EscapeCsv(string value)
{
    if (value.IndexOfAny([',', '"', '\r', '\n']) < 0)
    {
        return value;
    }

    return "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}

static List<string> ParseCsvLine(string line)
{
    var rows = ParseCsv(line);
    return rows.Count > 0 ? rows[0] : [];
}

static List<List<string>> ParseCsv(string content)
{
    var rows = new List<List<string>>();
    var row = new List<string>();
    var field = new StringBuilder();
    var inQuotes = false;

    for (var i = 0; i < content.Length; i++)
    {
        var ch = content[i];
        if (inQuotes)
        {
            if (ch == '"')
            {
                if (i + 1 < content.Length && content[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = false;
                }
            }
            else
            {
                field.Append(ch);
            }
        }
        else
        {
            if (ch == '"')
            {
                inQuotes = true;
            }
            else if (ch == ',')
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if (ch == '\r')
            {
                if (i + 1 < content.Length && content[i + 1] == '\n')
                {
                    i++;
                }

                row.Add(field.ToString());
                field.Clear();
                rows.Add(row);
                row = new List<string>();
            }
            else if (ch == '\n')
            {
                row.Add(field.ToString());
                field.Clear();
                rows.Add(row);
                row = new List<string>();
            }
            else
            {
                field.Append(ch);
            }
        }
    }

    if (field.Length > 0 || row.Count > 0)
    {
        row.Add(field.ToString());
        rows.Add(row);
    }

    return rows;
}

sealed record Options(
    decimal Threshold,
    string SourcePath,
    string OutputPath,
    string LigaturesPath,
    string ExclusionsPath,
    string? Sha256FilePath,
    bool NoDownload);

sealed class MergedWord(string rawWord)
{
    public string RawWord { get; } = rawWord;
    public SortedSet<string> Genders { get; } = new(StringComparer.Ordinal);
    public decimal Frequency { get; set; }
    public int Homographs { get; set; }
}

sealed record CandidateRow(
    string Word,
    string Tiles,
    int Length,
    string Gender,
    decimal Frequency,
    int Homographs,
    string MultipleMeanings,
    string Notes);
