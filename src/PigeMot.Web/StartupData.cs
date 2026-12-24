using System.Text.Json;
using PigeMot.Web.Accounts;
using PigeMot.Web.Data;
using PigeMot.Web.Game;

namespace PigeMot.Web;

/// <summary>Creates the first admin, and the demo puzzles when they are asked for.</summary>
public static class StartupData
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await SeedAdminAsync(scope.ServiceProvider);
        if (scope.ServiceProvider.GetRequiredService<IConfiguration>().GetValue<bool>("Demo:SeedPuzzles"))
        {
            await SeedDemoPuzzlesAsync(scope.ServiceProvider);
        }
    }

    private static async Task SeedAdminAsync(IServiceProvider services)
    {
        if (await AdminExistsAsync(services.GetRequiredService<DataApiClient>()))
        {
            return;
        }
        var configuration = services.GetRequiredService<IConfiguration>();
        var error = await services.GetRequiredService<AccountService>().CreateAsync(
            configuration["Admin:Username"] ?? "", configuration["Admin:Password"] ?? "", Roles.Admin);
        if (error is not null)
        {
            throw new InvalidOperationException(
                $"Could not create the first admin from Admin:Username and Admin:Password. {error}");
        }
    }

    /// <summary>The first call to the data service, so the one that shows a wrong address.</summary>
    public static async Task<bool> AdminExistsAsync(DataApiClient data)
    {
        try
        {
            return await data.AdminExistsAsync();
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or TaskCanceledException)
        {
            throw new InvalidOperationException(
                $"The data service of the game does not answer correctly at {data.BaseAddress} (DataApi:BaseUrl). "
                + "If it is running, another container may have the same name on a network that the app shares. "
                + exception.Message, exception);
        }
    }

    private static async Task SeedDemoPuzzlesAsync(IServiceProvider services)
    {
        if (await services.GetRequiredService<DataApiClient>().AnyPuzzleExistsAsync())
        {
            return;
        }
        var directory = Path.Combine(services.GetRequiredService<IWebHostEnvironment>().ContentRootPath, "Demo");
        var puzzles = JsonSerializer.Deserialize<List<DemoPuzzle>>(
            await File.ReadAllTextAsync(Path.Combine(directory, "puzzles.json")), JsonSerializerOptions.Web)!;
        var admin = services.GetRequiredService<PuzzleAdminService>();
        var date = services.GetRequiredService<GameCalendar>().Today;
        foreach (var puzzle in puzzles)
        {
            var images = new List<ImageInput>();
            foreach (var file in puzzle.Images)
            {
                images.Add(new(
                    null,
                    await File.ReadAllBytesAsync(Path.Combine(directory, file)),
                    "Pige-Mot (démo)", "Noto Emoji, Google", "SIL Open Font License 1.1"));
            }
            var error = await admin.CreateAsync(puzzle.Word, date, images);
            if (error is not null)
            {
                throw new InvalidOperationException($"Could not create the demo puzzle for {date:yyyy-MM-dd}. {error}");
            }
            date = date.AddDays(1);
        }
    }

    private record DemoPuzzle(string Word, List<string> Images);
}
