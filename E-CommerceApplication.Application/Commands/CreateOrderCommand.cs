using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Application.Commands;

[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
public class CreateOrderCommand
{
    public decimal TotalAmount { get; set; }
    
    public required string  CustomerPhoneNumber { get; set; }
    
    public required string ShippingCountry { get; set; }
    
    public required string ShippingCity { get; set; }
    
    public required string ShippingState { get; set; }
    
    public required string ShippingAddress { get; set; }
}