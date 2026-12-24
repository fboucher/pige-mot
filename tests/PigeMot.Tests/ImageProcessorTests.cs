using System.Text;
using PigeMot.Web.Game;
using SkiaSharp;

namespace PigeMot.Tests;

public class ImageProcessorTests
{
    [Theory]
    [InlineData(3000, 2000, 1080, 720)]
    [InlineData(1440, 2160, 720, 1080)]
    [InlineData(400, 300, 400, 300)] // Never enlarged
    public void Shrinks_the_shorter_side(int width, int height, int expectedWidth, int expectedHeight)
    {
        using var result = SKBitmap.Decode(ImageProcessor.Process(Picture(width, height)));

        Assert.Equal((expectedWidth, expectedHeight), (result.Width, result.Height));
    }

    // The picture is red, green / blue, white. Each value gives the corners once upright:
    // top left, top right, bottom left, bottom right.
    [Theory]
    [InlineData(1, "RGBW")]
    [InlineData(2, "GRWB")]
    [InlineData(3, "WBGR")]
    [InlineData(4, "BWRG")]
    [InlineData(5, "RBGW")]
    [InlineData(6, "BRWG")]
    [InlineData(7, "WGBR")]
    [InlineData(8, "GWRB")]
    public void Turns_a_photo_upright_and_removes_its_metadata(byte orientation, string corners)
    {
        var photo = WithExif(Picture(60, 40), orientation);

        var result = ImageProcessor.Process(photo)!;

        using var bitmap = SKBitmap.Decode(result);
        Assert.Equal(orientation >= 5 ? (40, 60) : (60, 40), (bitmap.Width, bitmap.Height));
        Assert.Equal(corners, string.Concat(
            ColorAt(bitmap, 0.2f, 0.2f), ColorAt(bitmap, 0.8f, 0.2f), ColorAt(bitmap, 0.2f, 0.8f), ColorAt(bitmap, 0.8f, 0.8f)));
        Assert.Contains("SECRET", Encoding.Latin1.GetString(photo));
        Assert.DoesNotContain("SECRET", Encoding.Latin1.GetString(result));
        Assert.DoesNotContain("EXIF", Encoding.Latin1.GetString(result).ToUpperInvariant());
    }

    [Fact]
    public void Refuses_a_damaged_picture() => Assert.Null(ImageProcessor.Process([0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3]));

    private static byte[] Picture(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            var (w, h) = (width / 2f, height / 2f);
            foreach (var (x, y, color) in new[]
                { (0f, 0f, SKColors.Red), (w, 0f, SKColors.Lime), (0f, h, SKColors.Blue), (w, h, SKColors.White) })
            {
                using var paint = new SKPaint { Color = color };
                canvas.DrawRect(x, y, w, h, paint);
            }
        }
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 95);
        return data.ToArray();
    }

    /// <summary>Adds an EXIF block with an orientation and a description, right after the JPEG marker.</summary>
    private static byte[] WithExif(byte[] jpeg, byte orientation)
    {
        byte[] text = [.. "SECRET\0\0"u8];
        byte[] tiff =
        [
            .. "II"u8, 42, 0, 8, 0, 0, 0,
            2, 0,
            0x0E, 0x01, 2, 0, (byte)text.Length, 0, 0, 0, 38, 0, 0, 0, // Description, stored at offset 38
            0x12, 0x01, 3, 0, 1, 0, 0, 0, orientation, 0, 0, 0,
            0, 0, 0, 0,
            .. text,
        ];
        byte[] exif = [.. "Exif\0\0"u8, .. tiff];
        return [0xFF, 0xD8, 0xFF, 0xE1, 0, (byte)(exif.Length + 2), .. exif, .. jpeg[2..]];
    }

    private static char ColorAt(SKBitmap bitmap, float x, float y)
    {
        var color = bitmap.GetPixel((int)(bitmap.Width * x), (int)(bitmap.Height * y));
        return (color.Red > 128, color.Green > 128, color.Blue > 128) switch
        {
            (true, false, false) => 'R',
            (false, true, false) => 'G',
            (false, false, true) => 'B',
            (true, true, true) => 'W',
            _ => '?',
        };
    }
}
