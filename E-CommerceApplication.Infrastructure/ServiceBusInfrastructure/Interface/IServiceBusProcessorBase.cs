namespace E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Interface;

public interface IServiceBusProcessorBase : IAsyncDisposable
{
    Task StartAsync(CancellationToken cancellationToken);
}