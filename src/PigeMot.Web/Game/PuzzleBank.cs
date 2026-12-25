using System.IO.Compression;
using System.Text.Json;
using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

/// <summary>A puzzle of an exported file, with the names of its pictures in the file.</summary>
public record PackedImage(string File, string Source, string Author, string License);

public record PackedPuzzle(string Word, List<PackedImage> Images);

public record ImportResult(int Added, int Skipped, List<string> Errors);

/// <summary>
/// Moves puzzles from one server to another, as one zip file: puzzles.json and the pictures. Accounts and
/// progress stay where they are.
/// </summary>
public class PuzzleBank(DataApiClient dataApi, ImageStore files, PuzzleAdminService admin)
{
    private const string Index = "puzzles.json";

    /// <summary>Writes the puzzles that are not withdrawn.</summary>
    public async Task ExportAsync(Stream output)
    {
        var images = (await dataApi.GetImagesAsync()).ToDictionary(image => image.Id);
        var packed = new List<PackedPuzzle>();
        // The pictures are already compressed.
        using var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
        var written = new HashSet<string>();
        foreach (var puzzle in (await dataApi.GetPuzzlesAsync()).Where(puzzle => !puzzle.Retired).OrderBy(puzzle => puzzle.Number))
        {
            var pictures = new List<PackedImage>();
            foreach (var id in puzzle.ImageIds)
            {
                if (files.Find(id) is not { } file || !images.TryGetValue(id, out var image))
                {
                    break;
                }
                var name = id + Path.GetExtension(file.Path);
                if (written.Add(name))
                {
                    await zip.CreateEntryFromFileAsync(file.Path, name, CompressionLevel.NoCompression);
                }
                pictures.Add(new(name, image.Source, image.Author, image.LicenseNotes));
            }
            if (pictures.Count == PuzzleAdminService.ImageCount)
            {
                packed.Add(new(puzzle.Word, pictures));
            }
        }
        await using var index = await zip.CreateEntry(Index).OpenAsync();
        await JsonSerializer.SerializeAsync(index, packed, JsonSerializerOptions.Web);
    }

    /// <summary>Adds the puzzles of a file, except the words that are already in the game.</summary>
    public async Task<ImportResult> ImportAsync(Stream input)
    {
        using var zip = new ZipArchive(input, ZipArchiveMode.Read, leaveOpen: true);
        var packed = await ReadIndexAsync(zip);
        // "Pêche" and "péché" have the same tiles, so one is enough.
        var used = (await dataApi.GetPuzzlesAsync()).Select(puzzle => WordLetters.Convert(puzzle.Word)).ToHashSet();
        var (added, skipped, errors) = (0, 0, new List<string>());
        foreach (var puzzle in packed)
        {
            if (!WordLetters.TryConvert(puzzle.Word, out var letters) || puzzle.Images.Count != PuzzleAdminService.ImageCount)
            {
                errors.Add($"« {puzzle.Word} » : ce mot ou ses images ne conviennent pas.");
            }
            else if (!used.Add(letters))
            {
                skipped++;
            }
            else if (await ReadPicturesAsync(zip, puzzle) is not { } inputs)
            {
                errors.Add($"« {puzzle.Word} » : une image manque ou est trop lourde.");
            }
            else if (await admin.CreateAsync(puzzle.Word, inputs) is { } error)
            {
                errors.Add($"« {puzzle.Word} » : {error}");
            }
            else
            {
                added++;
            }
        }
        return new(added, skipped, errors);
    }

    /// <summary>Throws <see cref="InvalidDataException"/> when the file is not an export of the game.</summary>
    public static async Task<List<PackedPuzzle>> ReadIndexAsync(ZipArchive zip)
    {
        var entry = zip.GetEntry(Index) ?? throw new InvalidDataException("The file has no list of puzzles.");
        await using var content = await entry.OpenAsync();
        try
        {
            var packed = await JsonSerializer.DeserializeAsync<List<PackedPuzzle>>(content, JsonSerializerOptions.Web);
            return packed is not null && packed.All(p => p is { Word: not null, Images: not null } && p.Images.All(i => i?.File is not null))
                ? packed
                : throw new InvalidDataException("The list of puzzles is not complete.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The list of puzzles cannot be read.", exception);
        }
    }

    private static async Task<List<ImageInput>?> ReadPicturesAsync(ZipArchive zip, PackedPuzzle puzzle)
    {
        var inputs = new List<ImageInput>();
        foreach (var image in puzzle.Images)
        {
            if (zip.GetEntry(image.File) is not { } entry || entry.Length > ImageStore.MaxBytes)
            {
                return null;
            }
            await using var content = await entry.OpenAsync();
            using var picture = new MemoryStream();
            await content.CopyToAsync(picture);
            inputs.Add(new(null, picture.ToArray(), image.Source ?? "", image.Author ?? "", image.License ?? ""));
        }
        return inputs;
    }
}
