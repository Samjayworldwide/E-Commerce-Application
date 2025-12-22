using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Application.Dtos.Response;

[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class CartItemResponse
{
    public Guid CartItemId { get; set; }
    
    public required string ProductName { get; set; }
    
    public required string ProductDescription { get; set; }
    
    public decimal ProductUnitPrice { get; set; }
    
    public decimal LineTotal { get; set; }
    
    public int Quantity { get; set; }
}