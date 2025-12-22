using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using Azure.Messaging.ServiceBus;
using E_CommerceApplication.Infrastructure.EmailInfrastructure.Interface;
using E_CommerceApplication.Infrastructure.Models;
using E_CommerceApplication.Infrastructure.Options;
using E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Interface;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Implementation;

[SuppressMessage("Usage", "CA1816:Dispose methods should call SuppressFinalize")]
public class ServiceBusEmailProcessor(
    IOptions<ServiceBusSettings> serviceBusOptions,
    ILogger<ServiceBusEmailProcessor> logger,
    ServiceBusClient serviceBusClient,
    IEmailService emailService) : IServiceBusProcessorBase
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

            _processor =
                serviceBusClient.CreateProcessor(_serviceBusSettings.EmailQueueName, serviceBusProcessorOptions);

            _processor.ProcessMessageAsync += ProcessEmail;

            _processor.ProcessErrorAsync += ErrorHandler;

            await _processor.StartProcessingAsync(cancellationToken);

            logger.LogInformation("Started processing email");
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

    private async Task ProcessEmail(ProcessMessageEventArgs processMessageEventArgs)
    {
        try
        {
            var body = processMessageEventArgs.Message.Body.ToString();

            logger.LogInformation("This is the message {message} received at {Time}", body,
                _dateTime.ToString(CultureInfo.InvariantCulture));

            var emailDetails = JsonSerializer.Deserialize<EmailDetails>(body);

            if (emailDetails == null)
            {
                logger.LogInformation("Email details received from queue is null");

                return;
            }

            await emailService.SendEmailAsync(emailDetails);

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