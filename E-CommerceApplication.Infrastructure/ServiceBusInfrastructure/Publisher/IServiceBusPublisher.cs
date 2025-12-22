namespace E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Publisher;

public interface IServiceBusPublisher
{
    Task PushToServiceBusQueueAsync<T>(T message, string queueName,
        CancellationToken cancellationToken = default);
}