namespace PigeMot.Web.Game;

/// <summary>
/// Puzzle images on the server volume. Files are named after a random id,
/// so neither the name nor the URL says anything about the answer.
/// </summary>
public class ImageStore
{
    public const int MaxBytes = 5 * 1024 * 1024;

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

    /// <summary>Recognizes an image from its first bytes. Returns null for anything else.</summary>
    public static string? DetectExtension(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith<byte>([0xFF, 0xD8, 0xFF]))
        {
            return ".jpg";
        }
        if (content.StartsWith<byte>([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return ".png";
        }
        if (content.Length >= 12 && content.StartsWith("RIFF"u8) && content[8..].StartsWith("WEBP"u8))
        {
            return ".webp";
        }
        return null;
    }

    public async Task SaveAsync(Guid id, byte[] content)
    {
        var extension = DetectExtension(content) ?? throw new ArgumentException("Not a supported image.", nameof(content));
        await File.WriteAllBytesAsync(PathOf(id, extension), content);
    }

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
