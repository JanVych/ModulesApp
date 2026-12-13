using ModulesApp.Services.Data;

namespace ModulesApp.Services;

// Deletes history records older than the retention set in HistorySettings, every day at 04:00 local time.
public class HistoryRetentionService
{
    private static readonly TimeSpan _runAt = TimeSpan.FromHours(4);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHostApplicationLifetime _lifetime;

    public HistoryRetentionService(IServiceScopeFactory scopeFactory, IHostApplicationLifetime lifetime)
    {
        _scopeFactory = scopeFactory;
        _lifetime = lifetime;
    }

    public void Start()
    {
        _ = Task.Run(() => RunAsync(_lifetime.ApplicationStopping));
    }

    private async Task RunAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(GetDelayToNextRun(), token);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var repository = scope.ServiceProvider.GetRequiredService<HistoryRepository>();
                var deleted = await repository.DeleteExpiredRecordsAsync(token);
                if (deleted > 0)
                {
                    Console.WriteLine($"History retention: deleted {deleted} records");
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"History retention error: {ex.Message}");
            }
        }
    }

    private static TimeSpan GetDelayToNextRun()
    {
        var nextRun = DateTime.Today.Add(_runAt);
        if (nextRun <= DateTime.Now)
        {
            nextRun = nextRun.AddDays(1);
        }
        // compare in UTC so DST changes do not shift the run
        var delay = nextRun.ToUniversalTime() - DateTime.UtcNow;
        return delay > TimeSpan.Zero ? delay : TimeSpan.Zero;
    }
}
