using PigeMot.Web.Data;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class ImageBankTests
{
    private static Image Image(string tags) => new(Guid.NewGuid(), "", "", "", tags);

    [Fact]
    public void Lists_matching_images_first_and_keeps_the_others_in_order()
    {
        Image[] images = [Image(""), Image("cheese"), Image("Mouse, animal"), Image("computer, mouse")];

        Assert.Equal([images[3], images[2], images[0], images[1]], ImageBank.Sort(images, "computer mouse"));
        Assert.Equal(images, ImageBank.Sort(images, " "));
    }
}
