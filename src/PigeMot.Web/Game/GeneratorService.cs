using Microsoft.Extensions.Options;
using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

/// <summary>Why the background service is or is not adding puzzles.</summary>
public enum GeneratorState { Active, NotConfigured, Paused, DailyLimitReached, EnoughPuzzles }

public record GeneratorStatus(GeneratorState State, int Today, PuzzleStock Stock);

/// <summary>Adds puzzles slowly, one word at a time, for as long as the app runs.</summary>
public class GeneratorService(
    IServiceScopeFactory scopes, IOptions<GeneratorOptions> options, IOptions<SuggestionOptions> claude,
    IOptions<PhotoOptions> pixabay, GameCalendar calendar, ILogger<GeneratorService> logger) : BackgroundService
{
    // Only one puzzle is made at a time.
    private readonly SemaphoreSlim turn = new(1);

    public bool IsBusy => turn.CurrentCount == 0;

    private bool IsConfigured => options.Value.DailyLimit > 0 && pixabay.Value.ApiKey.Length > 0
        && claude.Value is { ApiKey.Length: > 0, Model.Length: > 0 };

    public async Task<GeneratorStatus> GetStatusAsync(DataApiClient dataApi)
    {
        var stock = await dataApi.GetPuzzleStockAsync();
        var today = (await dataApi.GetGeneratorLogAsync()).Count(entry => calendar.DayOf(entry.CreatedAt) == calendar.Today);
        var paused = await dataApi.IsGeneratorPausedAsync();
        return new(Decide(IsConfigured, paused, today, stock, options.Value), today, stock);
    }

    public static GeneratorState Decide(bool configured, bool paused, int today, PuzzleStock stock, GeneratorOptions options) =>
        !configured ? GeneratorState.NotConfigured
        : paused ? GeneratorState.Paused
        : today >= options.DailyLimit ? GeneratorState.DailyLimitReached
        : stock.Waiting >= options.Target ? GeneratorState.EnoughPuzzles
        : GeneratorState.Active;

    /// <summary>
    /// Tries one word now if the service is configured and within its daily limit, even when paused or when
    /// there are enough puzzles: the admin asked for it.
    /// </summary>
    public Task TryNowAsync(CancellationToken stop = default) =>
        RunOnceAsync(state => state is not (GeneratorState.NotConfigured or GeneratorState.DailyLimitReached), stop);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!IsConfigured)
        {
            logger.LogInformation("The puzzle generator is off: it needs both API keys and a daily limit above zero.");
            return;
        }
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, options.Value.IntervalMinutes)));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunOnceAsync(state => state == GeneratorState.Active, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The app is stopping.
        }
    }

    private async Task RunOnceAsync(Func<GeneratorState, bool> allowed, CancellationToken stop)
    {
        if (!await turn.WaitAsync(0, stop))
        {
            return;
        }
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var status = await GetStatusAsync(scope.ServiceProvider.GetRequiredService<DataApiClient>());
            if (allowed(status.State))
            {
                var entry = await scope.ServiceProvider.GetRequiredService<PuzzleGenerator>().CreateOneAsync(stop);
                logger.LogInformation("Puzzle generator: {Word} {Outcome}. {Detail}", entry.Word, entry.Outcome, entry.Detail);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !stop.IsCancellationRequested)
        {
            // Whatever goes wrong here, the game itself keeps running.
            logger.LogError(ex, "The puzzle generator could not finish.");
        }
        finally
        {
            turn.Release();
        }
    }
}
