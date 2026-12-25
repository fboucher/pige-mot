using System.IO.Compression;
using System.Text;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class PuzzleBankTests
{
    private static async Task<List<PackedPuzzle>> ReadAsync(string name, string content)
    {
        var bytes = new MemoryStream();
        using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var entry = zip.CreateEntry(name).Open();
            entry.Write(Encoding.UTF8.GetBytes(content));
        }
        bytes.Position = 0;
        using var read = new ZipArchive(bytes, ZipArchiveMode.Read);
        return await PuzzleBank.ReadIndexAsync(read);
    }

    [Fact]
    public async Task Reads_the_list_of_puzzles()
    {
        var packed = await ReadAsync("puzzles.json", """[{"word":"Cœur","images":[{"file":"a.webp","source":"s","author":"a","license":"l"}]}]""");

        Assert.Equal("Cœur", packed.Single().Word);
        Assert.Equal("a.webp", packed.Single().Images.Single().File);
    }

    [Theory]
    [InlineData("other.txt", "[]")]
    [InlineData("puzzles.json", "not json")]
    [InlineData("puzzles.json", "null")]
    [InlineData("puzzles.json", """[{"images":[]}]""")]
    [InlineData("puzzles.json", """[{"word":"chat","images":[null]}]""")]
    public async Task Refuses_another_file(string name, string content) =>
        await Assert.ThrowsAsync<InvalidDataException>(() => ReadAsync(name, content));
}
