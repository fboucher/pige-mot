using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class PhotoSearchTests
{
    // Shortened from the example of Pixabay's documentation.
    private const string Answer = """
        {"total": 4692, "totalHits": 25, "hits": [{"id": 195893,
         "pageURL": "https://pixabay.com/en/blossom-bloom-flower-195893/", "type": "photo", "tags": "blossom, bloom, flower",
         "webformatURL": "https://pixabay.com/get/35bbf209e13e39d2_640.jpg",
         "largeImageURL": "https://pixabay.com/get/ed6a99fd0a76647_1280.jpg", "user_id": 48777, "user": "Josch13"}]}
        """;

    private class Handler(HttpStatusCode status, string content) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!.AbsoluteUri);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(content) });
        }
    }

    private static PhotoSearch Create(Handler handler, string key = "secret") => new(
        new HttpClient(handler), new MemoryCache(new MemoryCacheOptions()),
        Options.Create(new PhotoOptions { ApiKey = key }), NullLogger<PhotoSearch>.Instance);

    [Fact]
    public async Task Reads_photos_and_asks_for_safe_ones()
    {
        var handler = new Handler(HttpStatusCode.OK, Answer);

        var (page, error) = await Create(handler).SearchAsync(" Fleur d'été ", "fr");

        Assert.Null(error);
        Assert.Equal(new Photo(195893, "https://pixabay.com/en/blossom-bloom-flower-195893/", "blossom, bloom, flower",
            "https://pixabay.com/get/35bbf209e13e39d2_640.jpg", "https://pixabay.com/get/ed6a99fd0a76647_1280.jpg", "Josch13"),
            Assert.Single(page!.Photos));
        Assert.True(page.HasMore);
        Assert.Equal("https://pixabay.com/api/?key=secret&q=fleur%20d%27%C3%A9t%C3%A9&lang=fr&image_type=photo&safesearch=true&per_page=24&page=1",
            Assert.Single(handler.Requests));
    }

    [Fact]
    public async Task Remembers_an_answer_but_not_another_page_or_language()
    {
        var handler = new Handler(HttpStatusCode.OK, Answer);
        var search = Create(handler);

        await search.SearchAsync("glace", "fr");
        await search.SearchAsync(" GLACE", "fr");
        Assert.Single(handler.Requests);

        Assert.False((await search.SearchAsync("glace", "fr", 2)).Page!.HasMore);
        await search.SearchAsync("glace", "en");
        Assert.Equal(3, handler.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "PIXABAY_API_KEY")]
    [InlineData(HttpStatusCode.TooManyRequests, "trop de demandes")]
    [InlineData(HttpStatusCode.InternalServerError, "ne répond pas")]
    public async Task Explains_a_refusal_and_tries_again_next_time(HttpStatusCode status, string expected)
    {
        var handler = new Handler(status, "[ERROR]");
        var search = Create(handler);

        Assert.Contains(expected, (await search.SearchAsync("glace", "fr")).Error);
        await search.SearchAsync("glace", "fr");
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task Survives_an_answer_that_is_not_json() =>
        Assert.NotNull((await Create(new Handler(HttpStatusCode.OK, "<html>")).SearchAsync("glace", "fr")).Error);

    [Fact]
    public async Task Never_sends_an_empty_or_too_long_search()
    {
        var handler = new Handler(HttpStatusCode.OK, Answer);
        var search = Create(handler);

        Assert.NotNull((await search.SearchAsync(" ", "fr")).Error);
        Assert.NotNull((await search.SearchAsync(new string('a', 101), "fr")).Error);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void Is_off_without_a_key() => Assert.False(Create(new Handler(HttpStatusCode.OK, ""), key: "").IsEnabled);
}
