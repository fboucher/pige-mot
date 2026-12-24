using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

/// <summary>
/// The images saved on the server. They stay when a puzzle no longer uses them, so that another
/// puzzle can. The messages it returns are shown to the admin.
/// </summary>
public class ImageBank(DataApiClient dataApi, ImageStore files, PhotoSearch photos)
{
    /// <summary>All images, those that match the search first, then the most recent first.</summary>
    public async Task<List<Image>> ListAsync(string search) => Sort(await dataApi.GetImagesAsync(), search);

    public static List<Image> Sort(IEnumerable<Image> images, string search)
    {
        var words = search.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return [.. images.OrderByDescending(image => words.Count(word => image.Tags.Contains(word, StringComparison.OrdinalIgnoreCase)))];
    }

    /// <summary>Copies a photo of Pixabay to the bank, or finds the copy that is already there.</summary>
    public async Task<(Image? Image, string? Error)> AddAsync(Photo photo, string search)
    {
        if (await dataApi.GetImageBySourceAsync(photo.PageUrl) is { } known)
        {
            return (known, null);
        }
        if (await photos.DownloadAsync(photo) is not { } content)
        {
            return (null, "Cette photo n'a pas pu être téléchargée de Pixabay. Réessayez, ou choisissez-en une autre.");
        }
        if (!ImageStore.IsSupported(content) || ImageProcessor.Process(content) is not { } picture)
        {
            return (null, "Cette photo ne peut pas être lue. Choisissez-en une autre.");
        }
        var image = new Image(Guid.NewGuid(), photo.PageUrl, photo.Author, Photo.License, $"{photo.Tags}, {search.Trim()}");
        await SaveAsync(image, picture);
        return (image, null);
    }

    /// <summary>Stores a picture made by <see cref="ImageProcessor"/>.</summary>
    public async Task SaveAsync(Image image, byte[] picture)
    {
        await files.SaveAsync(image.Id, picture);
        try
        {
            await dataApi.CreateImageAsync(image);
        }
        catch
        {
            files.Delete(image.Id);
            throw;
        }
    }

    /// <summary>Removes an image. Returns false when a puzzle uses it.</summary>
    public async Task<bool> TryDeleteAsync(Guid id)
    {
        // The database refuses it when a puzzle refers to the image, and the file is then kept.
        if (!await dataApi.TryDeleteImageAsync(id))
        {
            return false;
        }
        files.Delete(id);
        return true;
    }
}
