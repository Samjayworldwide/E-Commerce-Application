using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Infrastructure.Models;

[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
public class PaymentDetails
{
    public Guid OrderId { get; set; }
    
    public Guid UserId { get; set; }

    public required string Email { get; set; }
    
    public decimal Amount { get; set; }
}