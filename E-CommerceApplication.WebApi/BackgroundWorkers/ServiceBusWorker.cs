using E_CommerceApplication.Infrastructure.EmailInfrastructure.Interface;
using E_CommerceApplication.Infrastructure.ServiceBusInfrastructure;
using E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Interface;

namespace E_CommerceApplication.WebApi.BackgroundWorkers;

public class ServiceBusWorker(IServiceScopeFactory serviceScopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var scope = serviceScopeFactory.CreateScope();

        var processors = scope.ServiceProvider
            .GetRequiredService<IEnumerable<IServiceBusProcessorBase>>();

        foreach (var processor in processors)
        {
            await processor.StartAsync(stoppingToken);
        }

        await Task.Delay(Timeout.Infinite, stoppingToken);
        // using var scope = serviceScopeFactory.CreateScope();
        //
        // var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
        //
        // var serviceBusPaymentProcessor = scope.ServiceProvider.GetRequiredService<IServiceBusPaymentProcessor>();
        //
        // await serviceBusPaymentProcessor.ProcessPaymentDetailsMessageFromQueue();
        //
        // await emailService.ProcessEmailDetailsMessageFromQueue();
        //
        // await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceScopeFactory.CreateScope();

        var processors = scope.ServiceProvider
            .GetRequiredService<IEnumerable<IServiceBusProcessorBase>>();

        foreach (var processor in processors)
        {
            await processor.DisposeAsync();
        }

        await base.StopAsync(cancellationToken);
        
        // using var scope = serviceScopeFactory.CreateScope();
        //
        // var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
        //
        // var serviceBusPaymentProcessor = scope.ServiceProvider.GetRequiredService<IServiceBusPaymentProcessor>();
        //
        // await serviceBusPaymentProcessor.DisposeAsync();
        //
        // await emailService.DisposeAsync();
        //
        // await base.StopAsync(cancellationToken);
    }
}