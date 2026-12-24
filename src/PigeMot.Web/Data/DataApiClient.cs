using System.Net;
using System.Text.Json;

namespace PigeMot.Web.Data;

/// <summary>Reads and writes data through Data API Builder's REST endpoint.</summary>
public class DataApiClient(HttpClient http)
{
    // "Image1Id" must become "image1_id", which is what the built-in snake_case policy does.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public Task<User?> GetUserAsync(Guid id) => GetOneAsync<User>($"User/id/{id}");

    public Task<User?> GetUserByNameAsync(string normalizedUsername) =>
        GetOneAsync<User>($"User?$filter={Filter($"normalized_username eq {Quote(normalizedUsername)}")}");

    public Task<List<User>> GetUsersAsync() => GetAsync<User>("User?$orderby=normalized_username&$first=1000");

    public async Task<bool> AdminExistsAsync() =>
        await GetOneAsync<User>($"User?$filter={Filter("role eq 'admin'")}&$first=1") is not null;

    /// <summary>Returns false when the username is already taken.</summary>
    public Task<bool> TryCreateUserAsync(User user) => TryCreateAsync("User", user);

    public Task<Puzzle?> GetPuzzleAsync(Guid id) => GetOneAsync<Puzzle>($"Puzzle/id/{id}");

    // Data API Builder only accepts a full timestamp here, even for a date column.
    public Task<Puzzle?> GetPuzzleByDateAsync(DateOnly date) =>
        GetOneAsync<Puzzle>($"Puzzle?$filter={Filter($"play_date eq {date:yyyy-MM-dd}T00:00:00Z")}");

    /// <summary>The most recent puzzles, starting with the last scheduled one.</summary>
    public Task<List<Puzzle>> GetPuzzlesAsync(int count) => GetAsync<Puzzle>($"Puzzle?$orderby=play_date desc&$first={count}");

    /// <summary>Returns false when the date already has a puzzle.</summary>
    public Task<bool> TryCreatePuzzleAsync(Puzzle puzzle) => TryCreateAsync("Puzzle", puzzle);

    public async Task CreateImageAsync(Image image)
    {
        if (!await TryCreateAsync("Image", image))
        {
            throw new HttpRequestException("The image already exists.");
        }
    }

    public async Task DeleteImageAsync(Guid id)
    {
        using var response = await http.DeleteAsync($"Image/id/{id}");
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            response.EnsureSuccessStatusCode();
        }
    }

    public async Task<bool> IsSolvedAsync(Guid userId, Guid puzzleId) =>
        await GetOneAsync<SolvedPuzzle>($"SolvedPuzzle/user_id/{userId}/puzzle_id/{puzzleId}") is not null;

    /// <summary>Records a solved puzzle. Solving it again changes nothing.</summary>
    public Task SaveSolvedAsync(SolvedPuzzle solved) => TryCreateAsync("SolvedPuzzle", solved);

    public Task<List<Hint>> GetHintsAsync(Guid userId, Guid puzzleId) =>
        GetAsync<Hint>($"Hint?$filter={Filter($"user_id eq {userId} and puzzle_id eq {puzzleId}")}");

    /// <summary>
    /// Records a bought hint. Buying the same one again changes nothing.
    /// Returns false when the database refuses it because the player does not have enough coins.
    /// </summary>
    public async Task<bool> TryBuyHintAsync(Hint hint)
    {
        using var response = await http.PostAsJsonAsync("Hint", hint, Json);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return false;
        }
        if (response.StatusCode != HttpStatusCode.Conflict)
        {
            response.EnsureSuccessStatusCode();
        }
        return true;
    }

    public async Task<int> GetCoinsAsync(Guid userId) =>
        (await GetOneAsync<CoinBalance>($"CoinBalance/user_id/{userId}"))?.Coins ?? 0;

    private async Task<T?> GetOneAsync<T>(string url) where T : class => (await GetAsync<T>(url)).FirstOrDefault();

    private async Task<List<T>> GetAsync<T>(string url)
    {
        using var response = await http.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return [];
        }
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ListResponse<T>>(Json))?.Value ?? [];
    }

    /// <summary>Returns false when a row with the same unique value exists.</summary>
    private async Task<bool> TryCreateAsync<T>(string entity, T row)
    {
        using var response = await http.PostAsJsonAsync(entity, row, Json);
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            return false;
        }
        response.EnsureSuccessStatusCode();
        return true;
    }

    private static string Filter(string expression) => Uri.EscapeDataString(expression);

    private static string Quote(string value) => $"'{value.Replace("'", "''")}'";

    private record ListResponse<T>(List<T> Value);
}
