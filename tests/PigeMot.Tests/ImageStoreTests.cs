using System.Text;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class ImageStoreTests
{
    [Fact]
    public void Recognizes_images_by_content()
    {
        Assert.True(ImageStore.IsSupported([0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.True(ImageStore.IsSupported([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]));
        Assert.True(ImageStore.IsSupported(Encoding.ASCII.GetBytes("RIFF1234WEBPVP8 ")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("RIFF")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'><script>alert(1)</script></svg>")]
    public void Refuses_everything_else(string content) =>
        Assert.False(ImageStore.IsSupported(Encoding.UTF8.GetBytes(content)));
}
