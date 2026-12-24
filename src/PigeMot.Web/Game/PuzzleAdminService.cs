using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

/// <summary>An image of the puzzle form: a saved image, or the content of a new one, which comes first.</summary>
public record ImageInput(Guid? Id, byte[]? Content, string Source, string Author, string LicenseNotes);

/// <summary>Creates, changes and removes puzzles. The messages it returns are shown to the admin.</summary>
public class PuzzleAdminService(DataApiClient dataApi, ImageBank bank, ILogger<PuzzleAdminService> logger)
{
    public const int ImageCount = 4;

    /// <summary>Creates a puzzle and returns null, or returns the reason why it was refused.</summary>
    public async Task<string?> CreateAsync(string word, DateOnly date, IReadOnlyList<ImageInput> inputs)
    {
        word = word.Trim().Normalize();
        if (CheckWord(word, out var letters) is { } wordError)
        {
            return wordError;
        }
        if (Prepare(inputs, out var pictures) is { } imageError)
        {
            return imageError;
        }
        if (await dataApi.GetPuzzleByDateAsync(date) is not null)
        {
            return DateTaken(date);
        }

        return await SaveWithImagesAsync(inputs, pictures, async ids =>
            await dataApi.TryCreatePuzzleAsync(new(
                Guid.NewGuid(), date, word, LetterTiles.Create(letters), ids[0], ids[1], ids[2], ids[3]))
                ? null
                : DateTaken(date));
    }

    /// <summary>
    /// Changes a puzzle and returns null, or returns the reason why it was refused. Once someone has
    /// played it, its letters and date stay, so that the saved progress keeps its meaning.
    /// </summary>
    public async Task<string?> UpdateAsync(Guid id, string word, DateOnly date, IReadOnlyList<ImageInput> inputs)
    {
        word = word.Trim().Normalize();
        if (CheckWord(word, out var letters) is { } wordError)
        {
            return wordError;
        }
        if (Prepare(inputs, out var pictures) is { } imageError)
        {
            return imageError;
        }
        if (await dataApi.GetPuzzleAsync(id) is not { } puzzle)
        {
            return "Ce mot n'existe plus.";
        }

        var sameLetters = letters == WordLetters.Convert(puzzle.Word);
        if ((!sameLetters || date != puzzle.PlayDate) && await dataApi.HasProgressAsync(id))
        {
            return "Quelqu'un a déjà joué ce mot. Vous pouvez changer ses images et ses accents, mais pas ses lettres ni sa date.";
        }
        if (date != puzzle.PlayDate && await dataApi.GetPuzzleByDateAsync(date) is not null)
        {
            return DateTaken(date);
        }

        return await SaveWithImagesAsync(inputs, pictures, async ids =>
            await dataApi.TryUpdatePuzzleAsync(new(
                id, date, word, sameLetters ? puzzle.Tiles : LetterTiles.Create(letters), ids[0], ids[1], ids[2], ids[3]))
                ? null
                : DateTaken(date));
    }

    /// <summary>Removes a puzzle nobody has played, but not its images, and returns null, or returns the reason why it was refused.</summary>
    public async Task<string?> DeleteAsync(Guid id)
    {
        // The database refuses it when progress refers to the puzzle.
        return await dataApi.TryDeletePuzzleAsync(id) ? null : "Quelqu'un a déjà joué ce mot. Il ne peut plus être supprimé.";
    }

    private static string DateTaken(DateOnly date) => $"Il y a déjà un mot prévu le {French.LongDate(date)}.";

    private static string? CheckWord(string word, out string letters)
    {
        var fits = WordLetters.TryConvert(word, out var converted);
        letters = converted ?? "";
        return fits
            ? null
            : $"Le mot doit avoir de {WordLetters.MinLength} à {WordLetters.MaxLength} lettres, sans espace ni trait d'union.";
    }

    /// <summary>Checks and shrinks the new pictures. The others stay null.</summary>
    private static string? Prepare(IReadOnlyList<ImageInput> inputs, out byte[]?[] pictures)
    {
        pictures = new byte[ImageCount][];
        for (var i = 0; i < ImageCount; i++)
        {
            if (inputs[i].Content is not { } content)
            {
                if (inputs[i].Id is null)
                {
                    return $"Choisissez l'image {i + 1}.";
                }
                continue;
            }
            if (content.Length > ImageStore.MaxBytes)
            {
                return $"L'image {i + 1} est trop lourde.";
            }
            if (!ImageStore.IsSupported(content))
            {
                return $"L'image {i + 1} n'est pas une image JPEG, PNG ou WebP.";
            }
            pictures[i] = ImageProcessor.Process(content);
            if (pictures[i] is null)
            {
                return $"L'image {i + 1} est abîmée ou trop grande.";
            }
        }
        return null;
    }

    /// <summary>
    /// Stores the new pictures, saves the puzzle that refers to them, then updates the notes of the
    /// other images. If the puzzle is not saved, the new pictures are removed.
    /// </summary>
    private async Task<string?> SaveWithImagesAsync(
        IReadOnlyList<ImageInput> inputs, byte[]?[] pictures, Func<Guid[], Task<string?>> save)
    {
        var ids = new Guid[ImageCount];
        var added = new List<Guid>();
        var saved = false;
        try
        {
            for (var i = 0; i < ImageCount; i++)
            {
                if (pictures[i] is { } picture)
                {
                    ids[i] = Guid.NewGuid();
                    await bank.SaveAsync(ToImage(ids[i], inputs[i]), picture);
                    added.Add(ids[i]);
                }
                else
                {
                    ids[i] = inputs[i].Id!.Value;
                }
            }
            if (await save(ids) is { } error)
            {
                return error;
            }
            saved = true;
        }
        finally
        {
            if (!saved)
            {
                await RemoveImagesAsync(added);
            }
        }

        for (var i = 0; i < ImageCount; i++)
        {
            if (pictures[i] is null)
            {
                await dataApi.UpdateImageAsync(ToImage(ids[i], inputs[i]));
            }
        }
        return null;
    }

    private async Task RemoveImagesAsync(IEnumerable<Guid> ids)
    {
        foreach (var id in ids)
        {
            try
            {
                await bank.TryDeleteAsync(id);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                logger.LogWarning(ex, "Could not remove the unused image {ImageId}.", id);
            }
        }
    }

    private static Image ToImage(Guid id, ImageInput input) =>
        new(id, input.Source.Trim(), input.Author.Trim(), input.LicenseNotes.Trim());
}
