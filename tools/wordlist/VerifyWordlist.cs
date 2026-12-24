using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

var scriptDir = GetScriptDirectory();
var extractScript = Path.Combine(scriptDir, "ExtractWordlist.cs");
var ligaturesPath = Path.Combine(scriptDir, "ligatures.csv");

var tempDir = Path.Combine(Path.GetTempPath(), $"pige-mot-wordlist-test-{Guid.NewGuid():N}");
Directory.CreateDirectory(tempDir);

var failures = new List<string>();
var passed = 0;

try
{
    var tsvPath = Path.Combine(tempDir, "fixture.tsv");
    var outputPath = Path.Combine(tempDir, "candidates.csv");
    var shaPath = Path.Combine(tempDir, "source.sha256");

    var fixtureTsv = string.Join("\n",
    [
        "ortho\tphon\tlemme\tcgram\tgenre\tnombre\tfreqlemfilms2\tfreqlemlivres\tfreqfilms2\tfreqlivres\tinfover\tnbhomogr\tnbhomoph\tislem",
        // Ligatures & non-ligatures
        "coeur\tk9R\tcoeur\tNOM\tm\ts\t400.74\t350.00\t400.74\t350.00\t\t1\t2\t1",
        "oeil\t9j\toeil\tNOM\tm\ts\t1234.59\t900.00\t1234.59\t900.00\t\t1\t1\t1",
        "moelle\tmwal\tmoelle\tNOM\tf\ts\t6.15\t5.00\t6.15\t5.00\t\t1\t1\t1",
        "maestro\tmaEstRo\tmaestro\tNOM\tm\ts\t5.96\t2.00\t5.96\t2.00\t\t1\t1\t1",
        "caecum\tsekOm\tcaecum\tNOM\tm\ts\t10.00\t1.00\t10.00\t1.00\t\t1\t1\t1",
        // Accents & cedilla
        "été\tete\tété\tNOM\tm\ts\t120.50\t180.25\t120.50\t180.25\t\t2\t4\t1",
        "leçon\tl@s§\tleçon\tNOM\tf\ts\t45.00\t60.10\t45.00\t60.10\t\t1\t1\t1",
        // Tile length boundaries: 2 (excluded), 3 (kept), 8 (kept), 9 (excluded)
        "os\tOs\tos\tNOM\tm\ts\t50.00\t50.00\t50.00\t50.00\t\t1\t2\t1",
        "ami\tami\tami\tNOM\tm\ts\t747.98\t500.00\t747.98\t500.00\t\t2\t3\t1",
        "oeillère\t9jER\toeillère\tNOM\tf\ts\t12.00\t8.00\t12.00\t8.00\t\t1\t1\t1",
        "éléphant\telef@\téléphant\tNOM\tm\ts\t30.00\t25.00\t30.00\t25.00\t\t1\t1\t1",
        "chocolats\tSokolA\tchocolats\tNOM\tm\tp\t30.00\t25.00\t30.00\t25.00\t\t1\t1\t1",
        "oeillères\t9jER\toeillères\tNOM\tf\tp\t15.00\t10.00\t15.00\t10.00\t\t1\t1\t1",
        // Non-NOM and non-lemma rows (must be ignored)
        "manger\tm@Ze\tmanger\tVER\t\t\t500.00\t400.00\t500.00\t400.00\t\t1\t1\t1",
        "chats\tSa\tchat\tNOM\tm\tp\t200.00\t150.00\t50.00\t40.00\t\t1\t2\t0",
        // Below frequency threshold (must be ignored at threshold 5)
        "hibou\tibu\thibou\tNOM\tm\ts\t4.99\t3.50\t4.99\t3.50\t\t1\t1\t1",
        // Duplicate word rows (must be merged)
        "voile\tvwal\tvoile\tNOM\tm\ts\t20.00\t15.00\t20.00\t15.00\t\t2\t3\t1",
        "voile\tvwal\tvoile\tNOM\tf\ts\t10.00\t35.50\t10.00\t35.50\t\t3\t3\t1",
        // Non-ASCII-letter punctuation (must be excluded)
        "chef-d'oeuvre\tSEfd9vR\tchef-d'oeuvre\tNOM\tm\ts\t50.00\t50.00\t50.00\t50.00\t\t1\t1\t1"
    ]) + "\n";

    await File.WriteAllTextAsync(tsvPath, fixtureTsv, new UTF8Encoding(false));

    // 1. First extraction run
    var run1 = await RunExtractorAsync(
        extractScript,
        ["--source", tsvPath, "--output", outputPath, "--ligatures", ligaturesPath, "--sha256-file", shaPath, "--no-download", "--threshold", "5"]);
    Assert(run1.ExitCode == 0, $"First run exits 0 (got {run1.ExitCode}: {run1.StdErr})");

    var firstBytes = await File.ReadAllBytesAsync(outputPath);
    var rows = ParseSimpleCsv(await File.ReadAllTextAsync(outputPath, Encoding.UTF8));
    var byWord = rows.ToDictionary(r => r["word"], StringComparer.Ordinal);

    // Required checks
    AssertRow(byWord, "cœur", tiles: "COEUR", length: "5", gender: "m", frequency: "400.74", homographs: "1");
    AssertRow(byWord, "œil", tiles: "OEIL", length: "4", gender: "m", frequency: "1234.59", homographs: "1");
    AssertRow(byWord, "moelle", tiles: "MOELLE", length: "6", gender: "f", frequency: "6.15", homographs: "1");
    AssertRow(byWord, "maestro", tiles: "MAESTRO", length: "7", gender: "m", frequency: "5.96", homographs: "1");
    AssertRow(byWord, "cæcum", tiles: "CAECUM", length: "6", gender: "m", frequency: "10.00", homographs: "1");
    AssertRow(byWord, "été", tiles: "ETE", length: "3", gender: "m", frequency: "180.25", homographs: "2");
    AssertRow(byWord, "leçon", tiles: "LECON", length: "5", gender: "f", frequency: "60.10", homographs: "1");

    // Length boundary checks: 2 excluded, 3 kept, 8 kept, 9 excluded
    Assert(!byWord.ContainsKey("os"), "2-letter tile word 'os' is excluded");
    AssertRow(byWord, "ami", tiles: "AMI", length: "3", gender: "m", frequency: "747.98", homographs: "2");
    AssertRow(byWord, "éléphant", tiles: "ELEPHANT", length: "8", gender: "m", frequency: "30.00", homographs: "1");
    AssertRow(byWord, "œillère", tiles: "OEILLERE", length: "8", gender: "f", frequency: "12.00", homographs: "1");
    Assert(!byWord.ContainsKey("chocolats"), "9-letter tile word 'chocolats' is excluded");
    Assert(!byWord.ContainsKey("œillères") && !byWord.ContainsKey("oeillères"), "9-letter tile ligature word 'oeillères' is excluded");

    // Filtering & merging checks
    Assert(!byWord.ContainsKey("manger"), "Non-NOM row 'manger' is excluded");
    Assert(!byWord.ContainsKey("chats"), "Non-lemma row 'chats' is excluded");
    Assert(!byWord.ContainsKey("hibou"), "Word below threshold 'hibou' is excluded");
    AssertRow(byWord, "voile", tiles: "VOILE", length: "5", gender: "f/m", frequency: "35.50", homographs: "3");

    // 2. Identical output on a second run
    var run2 = await RunExtractorAsync(
        extractScript,
        ["--source", tsvPath, "--output", outputPath, "--ligatures", ligaturesPath, "--sha256-file", shaPath, "--no-download", "--threshold", "5"]);
    Assert(run2.ExitCode == 0, $"Second run exits 0 (got {run2.ExitCode}: {run2.StdErr})");
    var secondBytes = await File.ReadAllBytesAsync(outputPath);
    Assert(firstBytes.SequenceEqual(secondBytes), "Second run produces byte-for-byte identical candidates.csv");

    // 3. Preserved review columns (including commas and quotes)
    var editedCsv = (await File.ReadAllTextAsync(outputPath, Encoding.UTF8))
        .Replace(
            "voile,VOILE,5,f/m,35.50,3,,",
            "voile,VOILE,5,f/m,35.50,3,yes,\"ship sail, \"\"veil\"\"\"",
            StringComparison.Ordinal);
    await File.WriteAllTextAsync(outputPath, editedCsv, new UTF8Encoding(false));

    var run3 = await RunExtractorAsync(
        extractScript,
        ["--source", tsvPath, "--output", outputPath, "--ligatures", ligaturesPath, "--sha256-file", shaPath, "--no-download", "--threshold", "5"]);
    Assert(run3.ExitCode == 0, $"Run preserving review columns exits 0 (got {run3.ExitCode}: {run3.StdErr})");

    var rowsAfterEdit = ParseSimpleCsv(await File.ReadAllTextAsync(outputPath, Encoding.UTF8));
    var voileRow = rowsAfterEdit.Single(r => r["word"] == "voile");
    Assert(voileRow["multiple_meanings"] == "yes", $"Preserved multiple_meanings ('{voileRow["multiple_meanings"]}')");
    Assert(voileRow["notes"] == "ship sail, \"veil\"", $"Preserved notes with comma and quotes ('{voileRow["notes"]}')");

    // 4. Exclusion file support
    var exclusionsPath = Path.Combine(tempDir, "exclusions.txt");
    await File.WriteAllTextAsync(exclusionsPath, "# Comment\nmoelle\n", new UTF8Encoding(false));
    var excludedOut = Path.Combine(tempDir, "candidates-excluded.csv");
    var run4 = await RunExtractorAsync(
        extractScript,
        ["--source", tsvPath, "--output", excludedOut, "--ligatures", ligaturesPath, "--exclusions", exclusionsPath, "--no-sha256-file", "--no-download", "--threshold", "5"]);
    Assert(run4.ExitCode == 0, $"Run with exclusions exits 0 (got {run4.ExitCode}: {run4.StdErr})");
    var rowsExcluded = ParseSimpleCsv(await File.ReadAllTextAsync(excludedOut, Encoding.UTF8));
    Assert(rowsExcluded.All(r => r["word"] != "moelle"), "Excluded word 'moelle' is removed");
    Assert(rowsExcluded.Any(r => r["word"] == "cœur"), "Non-excluded word 'cœur' remains");

    // 5. Unclassified oe/ae word fails with a clear message
    var unclassifiedTsv = Path.Combine(tempDir, "unclassified.tsv");
    await File.WriteAllTextAsync(
        unclassifiedTsv,
        "ortho\tphon\tlemme\tcgram\tgenre\tnombre\tfreqlemfilms2\tfreqlemlivres\tfreqfilms2\tfreqlivres\tinfover\tnbhomogr\tnbhomoph\tislem\n" +
        "zoetrope\tzoetRop\tzoetrope\tNOM\tm\ts\t10.00\t10.00\t10.00\t10.00\t\t1\t1\t1\n",
        new UTF8Encoding(false));
    var run5 = await RunExtractorAsync(
        extractScript,
        ["--source", unclassifiedTsv, "--output", Path.Combine(tempDir, "fail.csv"), "--ligatures", ligaturesPath, "--no-sha256-file", "--no-download", "--threshold", "5"]);
    Assert(run5.ExitCode != 0, "Unclassified 'oe' word fails with non-zero exit code");
    Assert(run5.StdErr.Contains("zoetrope", StringComparison.Ordinal), "Failure message names the unclassified word 'zoetrope'");
}
finally
{
    if (Directory.Exists(tempDir))
    {
        Directory.Delete(tempDir, recursive: true);
    }
}

Console.WriteLine($"Checks passed: {passed}, failed: {failures.Count}");
if (failures.Count > 0)
{
    foreach (var failure in failures)
    {
        Console.Error.WriteLine($"FAIL: {failure}");
    }

    return 1;
}

return 0;

void Assert(bool condition, string message)
{
    if (condition)
    {
        passed++;
        Console.WriteLine($"PASS: {message}");
    }
    else
    {
        failures.Add(message);
    }
}

void AssertRow(
    Dictionary<string, Dictionary<string, string>> byWord,
    string word,
    string tiles,
    string length,
    string gender,
    string frequency,
    string homographs)
{
    if (!byWord.TryGetValue(word, out var row))
    {
        failures.Add($"Expected row for '{word}' was missing.");
        return;
    }

    Assert(
        row["tiles"] == tiles &&
        row["length"] == length &&
        row["gender"] == gender &&
        row["frequency"] == frequency &&
        row["homographs"] == homographs,
        $"Row '{word}' -> tiles={tiles}, length={length}, gender={gender}, frequency={frequency}, homographs={homographs}");
}

static string GetScriptDirectory([CallerFilePath] string callerPath = "")
    => Path.GetDirectoryName(Path.GetFullPath(callerPath))!;

static async Task<(int ExitCode, string StdOut, string StdErr)> RunExtractorAsync(string scriptPath, string[] scriptArgs)
{
    var psi = new ProcessStartInfo("dotnet")
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false
    };
    psi.ArgumentList.Add("run");
    psi.ArgumentList.Add(scriptPath);
    psi.ArgumentList.Add("--");
    foreach (var arg in scriptArgs)
    {
        psi.ArgumentList.Add(arg);
    }

    using var proc = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start dotnet.");
    var stdOutTask = proc.StandardOutput.ReadToEndAsync();
    var stdErrTask = proc.StandardError.ReadToEndAsync();
    await proc.WaitForExitAsync();
    return (proc.ExitCode, await stdOutTask, await stdErrTask);
}

static List<Dictionary<string, string>> ParseSimpleCsv(string content)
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
        else if (ch == '"')
        {
            inQuotes = true;
        }
        else if (ch == ',')
        {
            row.Add(field.ToString());
            field.Clear();
        }
        else if (ch is '\r' or '\n')
        {
            if (ch == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
            {
                i++;
            }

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

    if (field.Length > 0 || row.Count > 0)
    {
        row.Add(field.ToString());
        rows.Add(row);
    }

    var header = rows[0];
    var result = new List<Dictionary<string, string>>();
    for (var i = 1; i < rows.Count; i++)
    {
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var c = 0; c < header.Count && c < rows[i].Count; c++)
        {
            dict[header[c]] = rows[i][c];
        }

        result.Add(dict);
    }

    return result;
}
