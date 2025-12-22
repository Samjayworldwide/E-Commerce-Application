using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.WebApi.Dtos.Request;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class CreateOrderDto
{
    public decimal TotalAmount { get; set; }
    
    public required string  CustomerPhoneNumber { get; set; }
    
    public required string ShippingCountry { get; set; }
    
    public required string ShippingCity { get; set; }
    
    public required string ShippingState { get; set; }
    
    public required string ShippingAddress { get; set; }
}