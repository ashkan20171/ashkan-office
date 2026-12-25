namespace Ashkan.Office.Api.Services;

public sealed class BackupScheduler(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<BackupScheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("BackupSchedule:Enabled")) { logger.LogInformation("Scheduled backups are disabled."); return; }
        var hours = Math.Clamp(configuration.GetValue<int?>("BackupSchedule:IntervalHours") ?? 24, 1, 720);
        using var timer = new PeriodicTimer(TimeSpan.FromHours(hours));
        logger.LogInformation("Scheduled full backups enabled; interval: {Hours} hours.", hours);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var backups = scope.ServiceProvider.GetRequiredService<BackupService>();
                await backups.CreateAsync("Scheduled", stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception) { logger.LogError(exception, "Scheduled backup failed."); }
        }
    }
}
