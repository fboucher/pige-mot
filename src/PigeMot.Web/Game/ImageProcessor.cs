using SkiaSharp;

namespace PigeMot.Web.Game;

/// <summary>
/// Makes an uploaded picture ready for the game. Drawing it again leaves its metadata behind:
/// a title or a GPS position could give away the answer, or where a photo was taken.
/// </summary>
public static class ImageProcessor
{
    /// <summary>
    /// Length of the shorter side. The game crops pictures to squares of at most about 360 CSS
    /// pixels, and tablet screens have two pixels for each of those.
    /// </summary>
    public const int ShortSide = 720;

    // A small file can describe a huge picture, which would fill the memory once decoded.
    private const long MaxPixels = 50_000_000;
    private const int Quality = 82;

    /// <summary>Returns an upright WebP picture without metadata, or null when the content cannot be read.</summary>
    public static byte[]? Process(byte[] content)
    {
        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data);
        if (codec is null || (long)codec.Info.Width * codec.Info.Height > MaxPixels)
        {
            return null;
        }

        var (width, height) = (codec.Info.Width, codec.Info.Height);
        // Asking for sRGB converts the colors, because the color profile is removed with the rest.
        using var srgb = SKColorSpace.CreateSrgb();
        using var source = SKBitmap.Decode(codec, new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul, srgb));
        if (source is null)
        {
            return null;
        }

        var (upright, sideways) = Orient(codec.EncodedOrigin, width, height);
        var (fullWidth, fullHeight) = sideways ? (height, width) : (width, height);
        var scale = Math.Min(1f, (float)ShortSide / Math.Min(width, height));
        var size = new SKImageInfo(
            Math.Max(1, (int)MathF.Round(fullWidth * scale)), Math.Max(1, (int)MathF.Round(fullHeight * scale)),
            SKColorType.Rgba8888, SKAlphaType.Premul, srgb);

        using var surface = SKSurface.Create(size);
        using var picture = SKImage.FromBitmap(source);
        surface.Canvas.Clear(SKColors.Transparent);
        surface.Canvas.Scale((float)size.Width / fullWidth, (float)size.Height / fullHeight);
        surface.Canvas.Concat(upright);
        surface.Canvas.DrawImage(picture, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var result = surface.Snapshot();
        using var encoded = result.Encode(SKEncodedImageFormat.Webp, Quality);
        return encoded.ToArray();
    }

    /// <summary>
    /// Cameras store photos as the sensor saw them, with a note that says how to turn them. This
    /// gives the matrix that applies the note, and whether width and height trade places.
    /// </summary>
    private static (SKMatrix Matrix, bool Sideways) Orient(SKEncodedOrigin origin, float w, float h) => origin switch
    {
        SKEncodedOrigin.TopRight => (new(-1, 0, w, 0, 1, 0, 0, 0, 1), false),
        SKEncodedOrigin.BottomRight => (new(-1, 0, w, 0, -1, h, 0, 0, 1), false),
        SKEncodedOrigin.BottomLeft => (new(1, 0, 0, 0, -1, h, 0, 0, 1), false),
        SKEncodedOrigin.LeftTop => (new(0, 1, 0, 1, 0, 0, 0, 0, 1), true),
        SKEncodedOrigin.RightTop => (new(0, -1, h, 1, 0, 0, 0, 0, 1), true),
        SKEncodedOrigin.RightBottom => (new(0, -1, h, -1, 0, w, 0, 0, 1), true),
        SKEncodedOrigin.LeftBottom => (new(0, 1, 0, -1, 0, w, 0, 0, 1), true),
        _ => (SKMatrix.Identity, false),
    };
}
