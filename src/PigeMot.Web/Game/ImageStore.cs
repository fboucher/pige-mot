namespace PigeMot.Web.Game;

/// <summary>
/// Puzzle images on the server volume. Files are named after a random id,
/// so neither the name nor the URL says anything about the answer.
/// </summary>
public class ImageStore
{
    /// <summary>Largest upload. Pictures are much smaller once stored.</summary>
    public const int MaxBytes = 15 * 1024 * 1024;

    // Pictures are stored as WebP. The other types are from before they were converted.
    private static readonly Dictionary<string, string> ContentTypes = new()
    {
        [".jpg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
    };

    private readonly string directory;

    public ImageStore(IConfiguration configuration)
    {
        directory = Path.GetFullPath(configuration["Images:Path"] ?? "/data/images");
        Directory.CreateDirectory(directory);
    }

    public static string Url(Guid id) => $"/images/{id}";

    /// <summary>Recognizes a JPEG, PNG or WebP image from its first bytes.</summary>
    public static bool IsSupported(ReadOnlySpan<byte> content) =>
        content.StartsWith<byte>([0xFF, 0xD8, 0xFF])
        || content.StartsWith<byte>([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A])
        || (content.Length >= 12 && content.StartsWith("RIFF"u8) && content[8..].StartsWith("WEBP"u8));

    /// <summary>Stores a picture made by <see cref="ImageProcessor"/>.</summary>
    public Task SaveAsync(Guid id, byte[] webp) => File.WriteAllBytesAsync(PathOf(id, ".webp"), webp);

    public (string Path, string ContentType)? Find(Guid id)
    {
        foreach (var (extension, contentType) in ContentTypes)
        {
            var path = PathOf(id, extension);
            if (File.Exists(path))
            {
                return (path, contentType);
            }
        }
        return null;
    }

    public void Delete(Guid id)
    {
        foreach (var extension in ContentTypes.Keys)
        {
            File.Delete(PathOf(id, extension));
        }
    }

    private string PathOf(Guid id, string extension) => Path.Combine(directory, id + extension);
}
