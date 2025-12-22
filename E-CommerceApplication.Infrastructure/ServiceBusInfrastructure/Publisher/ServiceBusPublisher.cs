using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;

namespace E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Publisher;

[SuppressMessage("Performance", "CA1873:Avoid potentially expensive logging")]
public class ServiceBusPublisher(
    ServiceBusClient serviceBusClient,
    ILogger<ServiceBusPublisher> logger) : IServiceBusPublisher
{
    private readonly ConcurrentDictionary<string, ServiceBusSender> _senders = new();

    public async Task PushToServiceBusQueueAsync<T>(T message, string queueName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var sender = _senders.GetOrAdd(queueName, serviceBusClient.CreateSender);

            var body = JsonSerializer.Serialize(message);

            var serviceBusMessage = new ServiceBusMessage(body);

            await sender.SendMessageAsync(serviceBusMessage, cancellationToken);

            logger.LogInformation("Message sent to queue {Queue} using provided connection string", queueName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send message to queue {Queue}", queueName);

            throw;
        }
    }
}