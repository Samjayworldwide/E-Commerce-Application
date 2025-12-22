using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Infrastructure.Options;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class ServiceBusSettings
{
    public required string ConnectionString { get; set; }
    
    public required string EmailQueueName { get; set; }
    
    public required string PaymentQueueName { get; set; }   
}