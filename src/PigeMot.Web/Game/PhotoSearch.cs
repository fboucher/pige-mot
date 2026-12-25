using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace PigeMot.Web.Game;

public class PhotoOptions
{
    public string ApiKey { get; set; } = "";

    /// <summary>Only changed to test against a stand-in for Pixabay.</summary>
    public string BaseUrl { get; set; } = "https://pixabay.com/api/";
}

/// <summary>A photo found on Pixabay.</summary>
/// <param name="PreviewUrl">Shown to the admin while choosing. Pixabay forbids any longer use of its addresses.</param>
/// <param name="DownloadUrl">The picture to copy to the server, up to 1280 pixels wide or high.</param>
public record Photo(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("pageURL")] string PageUrl,
    [property: JsonPropertyName("tags")] string Tags,
    [property: JsonPropertyName("webformatURL")] string PreviewUrl,
    [property: JsonPropertyName("largeImageURL")] string DownloadUrl,
    [property: JsonPropertyName("user")] string Author)
{
    public const string License = "Pixabay Content License";
}

public record PhotoPage(IReadOnlyList<Photo> Photos, bool HasMore);

/// <summary>Finds photos on Pixabay. See docs/photos.md. The messages it returns are shown to the admin.</summary>
public class PhotoSearch(HttpClient http, IMemoryCache cache, IOptions<PhotoOptions> options, ILogger<PhotoSearch> logger)
{
    public const int PageSize = 24;
    /// <summary>Longest search that Pixabay accepts.</summary>
    public const int MaxQueryLength = 100;

    // Pixabay requires it, and its picture addresses stop working after the same time.
    private static readonly TimeSpan CacheTime = TimeSpan.FromHours(24);

    // One search at a time, so that four pictures with the same search make one request.
    private static readonly SemaphoreSlim Turn = new(1);

    public bool IsEnabled => options.Value.ApiKey.Length > 0;

    /// <summary>Returns a page of photos, or the reason why there are none.</summary>
    /// <param name="language">Language of the query: "fr" or "en".</param>
    public async Task<(PhotoPage? Page, string? Error)> SearchAsync(string query, string language, int page = 1)
    {
        query = query.Trim().ToLowerInvariant();
        if (query is "" or { Length: > MaxQueryLength })
        {
            return (null, $"Écrivez une recherche de {MaxQueryLength} caractères au plus.");
        }
        await Turn.WaitAsync();
        try
        {
            return await FindAsync(query, language, page);
        }
        finally
        {
            Turn.Release();
        }
    }

    private async Task<(PhotoPage? Page, string? Error)> FindAsync(string query, string language, int page)
    {
        var cacheKey = (nameof(PhotoSearch), query, language, page);
        if (cache.TryGetValue(cacheKey, out PhotoPage? known))
        {
            return (known, null);
        }

        try
        {
            using var response = await http.GetAsync(
                $"{options.Value.BaseUrl}?key={Uri.EscapeDataString(options.Value.ApiKey)}&q={Uri.EscapeDataString(query)}"
                + $"&lang={language}&image_type=photo&safesearch=true&per_page={PageSize}&page={page}");
            if (!response.IsSuccessStatusCode)
            {
                logger.LogError("Pixabay refused a search with status {Status}.", (int)response.StatusCode);
                return (null, response.StatusCode switch
                {
                    HttpStatusCode.TooManyRequests => "Pixabay reçoit trop de demandes. Réessayez dans une minute.",
                    HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                        "Pixabay refuse la recherche. Vérifiez PIXABAY_API_KEY.",
                    _ => "Pixabay ne répond pas. Réessayez dans quelques instants.",
                });
            }
            var reply = await response.Content.ReadFromJsonAsync<Reply>();
            var found = new PhotoPage(reply?.Hits ?? [], page * PageSize < (reply?.TotalHits ?? 0));
            cache.Set(cacheKey, found, CacheTime);
            return (found, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(ex, "Could not search for photos.");
            return (null, "Pixabay ne répond pas. Réessayez dans quelques instants.");
        }
    }

    /// <summary>Copies a chosen photo to the server. Returns null when that fails.</summary>
    public Task<byte[]?> DownloadAsync(Photo photo) => DownloadAsync(photo, photo.DownloadUrl);

    /// <summary>The smaller picture, enough to judge a photo.</summary>
    public Task<byte[]?> DownloadPreviewAsync(Photo photo) => DownloadAsync(photo, photo.PreviewUrl);

    private async Task<byte[]?> DownloadAsync(Photo photo, string url)
    {
        try
        {
            return await http.GetByteArrayAsync(url);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogError(ex, "Could not download the photo {PhotoId}.", photo.Id);
            return null;
        }
    }

    private record Reply(
        [property: JsonPropertyName("totalHits")] int TotalHits,
        [property: JsonPropertyName("hits")] List<Photo> Hits);
}
