using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.WebApi.Dtos.Request;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class AddToCartDto
{
    public Guid ProductId { get; set; }
    
    public int Quantity { get; set; }
}