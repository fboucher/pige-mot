using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace PigeMot.Web.Data;

/// <summary>Reads and writes data through Data API Builder's REST endpoint.</summary>
public class DataApiClient(HttpClient http)
{
    public Uri? BaseAddress => http.BaseAddress;

    // Far more than the puzzles and images the game will hold. Data API Builder returns 100 rows when no limit is given.
    private const int ListLimit = 10000;

    // "Image1Id" must become "image1_id", which is what the built-in snake_case policy does.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public Task<User?> GetUserAsync(Guid id) => GetOneAsync<User>($"User/id/{id}");

    public Task<User?> GetUserByNameAsync(string normalizedUsername) =>
        GetOneAsync<User>($"User?$filter={Filter($"normalized_username eq {Quote(normalizedUsername)}")}");

    public Task<List<User>> GetUsersAsync() => GetAsync<User>($"User?$orderby=normalized_username&$first={ListLimit}");

    public async Task<bool> AdminExistsAsync() =>
        await GetOneAsync<User>($"User?$filter={Filter("role eq 'admin'")}&$first=1") is not null;

    /// <summary>Returns false when the username is already taken.</summary>
    public Task<bool> TryCreateUserAsync(User user) => TryCreateAsync("User", user);

    /// <summary>Changes the password. A new session version makes the existing sessions invalid.</summary>
    public Task UpdatePasswordAsync(Guid userId, string passwordHash, int sessionVersion) =>
        UpdateAsync($"User/id/{userId}", new { PasswordHash = passwordHash, SessionVersion = sessionVersion });

    public Task SetBlockedAsync(Guid userId, bool blocked) => UpdateAsync($"User/id/{userId}", new { Blocked = blocked });

    public Task<List<AllowedEmail>> GetAllowedEmailsAsync() => GetAsync<AllowedEmail>($"AllowedEmail?$orderby=email&$first={ListLimit}");

    public Task<AllowedEmail?> GetAllowedEmailAsync(string email) =>
        GetOneAsync<AllowedEmail>($"AllowedEmail?$filter={Filter($"email eq {Quote(email)}")}");

    /// <summary>Returns false when the email is already allowed.</summary>
    public Task<bool> TryCreateAllowedEmailAsync(AllowedEmail email) => TryCreateAsync("AllowedEmail", email);

    public Task DeleteAllowedEmailAsync(string email) => DeleteAsync($"AllowedEmail/email/{Uri.EscapeDataString(email)}");

    public Task UpdateSessionVersionAsync(Guid userId, int sessionVersion) =>
        UpdateAsync($"User/id/{userId}", new { SessionVersion = sessionVersion });

    public Task<Puzzle?> GetPuzzleAsync(Guid id) => GetOneAsync<Puzzle>($"Puzzle/id/{id}");

    /// <summary>All puzzles, the newest first.</summary>
    public Task<List<Puzzle>> GetPuzzlesAsync() => GetAsync<Puzzle>($"Puzzle?$orderby=number desc&$first={ListLimit}");

    public async Task<bool> AnyPuzzleExistsAsync() => await GetOneAsync<Puzzle>("Puzzle?$first=1") is not null;

    public Task CreatePuzzleAsync(Puzzle puzzle) => CreateAsync("Puzzle", puzzle);

    public Task UpdatePuzzleAsync(Puzzle puzzle) => UpdateAsync($"Puzzle/id/{puzzle.Id}", new
    {
        puzzle.Word, puzzle.Tiles, puzzle.Image1Id, puzzle.Image2Id, puzzle.Image3Id, puzzle.Image4Id,
    });

    public Task SetPuzzleRetiredAsync(Guid id, bool retired) => UpdateAsync($"Puzzle/id/{id}", new { Retired = retired });

    public async Task<PuzzleStock> GetPuzzleStockAsync() =>
        await GetOneAsync<PuzzleStock>("PuzzleStock") ?? new(0, 0);

    /// <summary>The puzzle the player is on, or null when they were never given one.</summary>
    public Task<PlayerPuzzle?> GetLastPlayerPuzzleAsync(Guid userId) => GetOneAsync<PlayerPuzzle>(
        $"PlayerPuzzle?$filter={Filter($"user_id eq {userId}")}&$orderby=position desc&$first=1");

    public Task<List<PlayerPuzzle>> GetPlayerPuzzlesAsync(Guid userId) =>
        GetAsync<PlayerPuzzle>($"PlayerPuzzle?$filter={Filter($"user_id eq {userId}")}&$first={ListLimit}");

    public async Task<bool> WasGivenAsync(Guid userId, Guid puzzleId) => await GetOneAsync<PlayerPuzzle>(
        $"PlayerPuzzle?$filter={Filter($"user_id eq {userId} and puzzle_id eq {puzzleId}")}&$first=1") is not null;

    /// <summary>Returns false when another device has just given the player a puzzle.</summary>
    public Task<bool> TryCreatePlayerPuzzleAsync(PlayerPuzzle given) => TryCreateAsync("PlayerPuzzle", given);

    /// <summary>Returns false when someone has solved the puzzle or bought a hint for it.</summary>
    public Task<bool> TryDeletePuzzleAsync(Guid id) => TryDeleteAsync($"Puzzle/id/{id}");

    /// <summary>Deletes a row. Returns false when the database refuses it because another row refers to it.</summary>
    private async Task<bool> TryDeleteAsync(string url)
    {
        using var response = await http.DeleteAsync(url);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return false;
        }
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            response.EnsureSuccessStatusCode();
        }
        return true;
    }

    /// <summary>True when someone has solved the puzzle or bought a hint for it.</summary>
    public async Task<bool> HasProgressAsync(Guid puzzleId)
    {
        var filter = Filter($"puzzle_id eq {puzzleId}");
        return await GetOneAsync<SolvedPuzzle>($"SolvedPuzzle?$filter={filter}&$first=1") is not null
            || await GetOneAsync<Hint>($"Hint?$filter={filter}&$first=1") is not null;
    }

    public Task<Image?> GetImageAsync(Guid id) => GetOneAsync<Image>($"Image/id/{id}");

    /// <summary>The saved images, most recent first.</summary>
    public Task<List<Image>> GetImagesAsync() => GetAsync<Image>($"Image?$orderby=created_at desc&$first={ListLimit}");

    public Task<Image?> GetImageBySourceAsync(string source) =>
        GetOneAsync<Image>($"Image?$filter={Filter($"source eq {Quote(source)}")}&$first=1");

    public Task UpdateImageAsync(Image image) =>
        UpdateAsync($"Image/id/{image.Id}", new { image.Source, image.Author, image.LicenseNotes });

    public Task CreateImageAsync(Image image) => CreateAsync("Image", image);

    /// <summary>Returns false when a puzzle uses the image.</summary>
    public Task<bool> TryDeleteImageAsync(Guid id) => TryDeleteAsync($"Image/id/{id}");

    /// <summary>Deletes a row. Does nothing when it is already gone.</summary>
    private async Task DeleteAsync(string url)
    {
        using var response = await http.DeleteAsync(url);
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            response.EnsureSuccessStatusCode();
        }
    }

    /// <summary>The suggested and rejected words, oldest first.</summary>
    public Task<List<WordIdea>> GetWordIdeasAsync() => GetAsync<WordIdea>($"WordIdea?$orderby=created_at,word&$first={ListLimit}");

    public Task<WordIdea?> GetWordIdeaAsync(string word) =>
        GetOneAsync<WordIdea>($"WordIdea?$filter={Filter($"word eq {Quote(word)}")}");

    /// <summary>Returns false when the word is already suggested or rejected.</summary>
    public Task<bool> TryCreateWordIdeaAsync(WordIdea idea) => TryCreateAsync("WordIdea", idea);

    public Task UpdateWordIdeaAsync(Guid id, bool rejected) =>
        UpdateAsync($"WordIdea/id/{id}", new { Rejected = rejected });

    public Task DeleteWordIdeaAsync(Guid id) => DeleteAsync($"WordIdea/id/{id}");

    /// <summary>What the background service did, most recent first.</summary>
    public Task<List<GeneratorLog>> GetGeneratorLogAsync() =>
        GetAsync<GeneratorLog>($"GeneratorLog?$orderby=created_at desc&$first={ListLimit}");

    public Task CreateGeneratorLogAsync(GeneratorLog entry) => CreateAsync("GeneratorLog", entry);

    public async Task<bool> IsGeneratorPausedAsync() =>
        await GetOneAsync<GeneratorSetting>("GeneratorSetting/id/1") is { Paused: true };

    public Task SetGeneratorPausedAsync(bool paused) => UpdateAsync("GeneratorSetting/id/1", new { Paused = paused });

    public async Task<bool> IsSolvedAsync(Guid userId, Guid puzzleId) =>
        await GetOneAsync<SolvedPuzzle>($"SolvedPuzzle/user_id/{userId}/puzzle_id/{puzzleId}") is not null;

    public Task<List<SolvedPuzzle>> GetSolvedAsync(Guid userId) =>
        GetAsync<SolvedPuzzle>($"SolvedPuzzle?$filter={Filter($"user_id eq {userId}")}&$first={ListLimit}");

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

    public Task CreatePlayerActionAsync(PlayerAction action) => CreateAsync("PlayerAction", action);

    public Task<List<PlayerStats>> GetPlayerStatsAsync() =>
        GetAsync<PlayerStats>($"PlayerStats?$orderby=username&$first={ListLimit}");

    public Task<List<WordStats>> GetWordStatsAsync() => GetAsync<WordStats>($"WordStats?$orderby=number&$first={ListLimit}");

    public async Task<GlobalStats?> GetGlobalStatsAsync() => await GetOneAsync<GlobalStats>("GlobalStats");

    public Task<List<DailySolved>> GetDailySolvedAsync() => GetAsync<DailySolved>("DailySolved?$orderby=day desc");

    public Task<List<WeeklyNewPlayers>> GetWeeklyNewPlayersAsync() =>
        GetAsync<WeeklyNewPlayers>("WeeklyNewPlayers?$orderby=week desc");

    public async Task<int> GetCoinsAsync(Guid userId) =>
        (await GetOneAsync<CoinBalance>($"CoinBalance/user_id/{userId}"))?.Coins ?? 0;

    private async Task<T?> GetOneAsync<T>(string url) where T : class => (await GetAsync<T>(url)).FirstOrDefault();

    private async Task<List<T>> GetAsync<T>(string url)
    {
        using var response = await http.GetAsync(url);
        // Data API Builder answers 200 with an empty list when no row matches, even for a key.
        // A 404 means that it does not know the table: it is not the data service of the game.
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ListResponse<T>>(Json))?.Value ?? [];
    }

    private async Task CreateAsync<T>(string entity, T row)
    {
        if (!await TryCreateAsync(entity, row))
        {
            throw new HttpRequestException("The new row conflicts with another one.");
        }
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

    private async Task UpdateAsync(string url, object changes)
    {
        if (!await TryUpdateAsync(url, changes))
        {
            throw new HttpRequestException("The change conflicts with another row.");
        }
    }

    /// <summary>Changes an existing row. Returns false when another row has the same unique value.</summary>
    private async Task<bool> TryUpdateAsync(string url, object changes)
    {
        using var request = new HttpRequestMessage(HttpMethod.Patch, url) { Content = JsonContent.Create(changes, options: Json) };
        // Without this, Data API Builder creates the row when it does not exist.
        request.Headers.IfMatch.Add(EntityTagHeaderValue.Any);
        using var response = await http.SendAsync(request);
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
