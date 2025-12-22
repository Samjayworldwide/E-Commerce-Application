using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using Azure.Messaging.ServiceBus;
using E_CommerceApplication.Infrastructure.Models;
using E_CommerceApplication.Infrastructure.Options;
using E_CommerceApplication.Infrastructure.PaystackInfrastructure.Interface;
using E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Interface;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Implementation;

[SuppressMessage("Performance", "CA1873:Avoid potentially expensive logging")]
public class ServiceBusPaymentProcessor(
    IOptions<ServiceBusSettings> serviceBusOptions,
    IPaystackService paystackService,
    ServiceBusClient serviceBusClient,
    ILogger<ServiceBusPaymentProcessor> logger) : IServiceBusProcessorBase
{
    private readonly ServiceBusSettings _serviceBusSettings =
        serviceBusOptions.Value ?? throw new ArgumentNullException(nameof(serviceBusOptions));

    private ServiceBusProcessor? _processor;

    private readonly DateTime _dateTime = DateTime.UtcNow.AddHours(1);
    
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            var serviceBusProcessorOptions = new ServiceBusProcessorOptions
            {
                AutoCompleteMessages = false,
                MaxConcurrentCalls = 1
            };

            _processor = serviceBusClient.CreateProcessor(_serviceBusSettings.PaymentQueueName, serviceBusProcessorOptions);

            _processor.ProcessMessageAsync += ProcessPayment;

            _processor.ProcessErrorAsync += ErrorHandler;

            await _processor.StartProcessingAsync(cancellationToken);

            logger.LogInformation("Started processing payment");
        }
        catch (Exception ex)
        {
            logger.LogInformation(ex, "Unable to process message from queue");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_processor != null)
        {
            await _processor.StopProcessingAsync();

            await _processor.DisposeAsync();
        }
    }

    private async Task ProcessPayment(ProcessMessageEventArgs processMessageEventArgs)
    {
        try
        {
            var body = processMessageEventArgs.Message.Body.ToString();

            logger.LogInformation("This is the message {message} received at {Time}", body,
                _dateTime.ToString(CultureInfo.InvariantCulture));

            var paymentDetails = JsonSerializer.Deserialize<PaymentDetails>(body);

            if (paymentDetails == null)
            {
                logger.LogInformation("Payment details received from queue is null");

                return;
            }

            await paystackService.ProcessPayment(paymentDetails);

            await processMessageEventArgs.CompleteMessageAsync(processMessageEventArgs.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing email in the queue");

            await processMessageEventArgs.AbandonMessageAsync(processMessageEventArgs.Message);
        }
    }

    private Task ErrorHandler(ProcessErrorEventArgs processErrorEventArgs)
    {
        logger.LogError(processErrorEventArgs.Exception, "Error processing email");

        return Task.CompletedTask;
    }
}