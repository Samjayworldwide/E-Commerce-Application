using E_CommerceApplication.WebApi.Seeders;

namespace E_CommerceApplication.WebApi.BackgroundWorkers;

public class DatabaseSeederService(IServiceProvider serviceProvider, ILogger<DatabaseSeederService> logger)
    : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await DatabaseSeeder.SeedAsync(serviceProvider);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to seed database");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}