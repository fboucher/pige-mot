using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

public record NewImage(byte[] Content, string Source, string Author, string LicenseNotes);

/// <summary>Creates puzzles. The messages it returns are shown to the admin.</summary>
public class PuzzleAdminService(DataApiClient dataApi, ImageStore images, ILogger<PuzzleAdminService> logger)
{
    public const int ImageCount = 4;

    /// <summary>Creates a puzzle and returns null, or returns the reason why it was refused.</summary>
    public async Task<string?> CreateAsync(string word, DateOnly date, IReadOnlyList<NewImage> newImages)
    {
        word = word.Trim().Normalize();
        if (!WordLetters.TryConvert(word, out var letters))
        {
            return $"Le mot doit avoir de {WordLetters.MinLength} à {WordLetters.MaxLength} lettres, sans espace ni trait d'union.";
        }
        if (newImages.Count != ImageCount)
        {
            return $"Il faut exactement {ImageCount} images.";
        }
        for (var i = 0; i < newImages.Count; i++)
        {
            if (newImages[i].Content.Length > ImageStore.MaxBytes)
            {
                return $"L'image {i + 1} est trop lourde.";
            }
            if (ImageStore.DetectExtension(newImages[i].Content) is null)
            {
                return $"L'image {i + 1} n'est pas une image JPEG, PNG ou WebP.";
            }
        }

        var dateTaken = $"Il y a déjà un mot prévu le {date:yyyy-MM-dd}.";
        if (await dataApi.GetPuzzleByDateAsync(date) is not null)
        {
            return dateTaken;
        }

        // Images go first because the puzzle refers to them. If a later step fails, they are removed.
        var ids = new List<Guid>();
        var created = false;
        try
        {
            foreach (var image in newImages)
            {
                var id = Guid.NewGuid();
                ids.Add(id);
                await images.SaveAsync(id, image.Content);
                await dataApi.CreateImageAsync(new(id, image.Source.Trim(), image.Author.Trim(), image.LicenseNotes.Trim()));
            }

            created = await dataApi.TryCreatePuzzleAsync(new(
                Guid.NewGuid(), date, word, LetterTiles.Create(letters), ids[0], ids[1], ids[2], ids[3]));
            return created ? null : dateTaken;
        }
        finally
        {
            if (!created)
            {
                await RemoveImagesAsync(ids);
            }
        }
    }

    private async Task RemoveImagesAsync(List<Guid> ids)
    {
        foreach (var id in ids)
        {
            try
            {
                // The database refuses this if a puzzle uses the image after all, and the file is then kept.
                await dataApi.DeleteImageAsync(id);
                images.Delete(id);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                logger.LogWarning(ex, "Could not remove the unused image {ImageId}.", id);
            }
        }
    }
}
