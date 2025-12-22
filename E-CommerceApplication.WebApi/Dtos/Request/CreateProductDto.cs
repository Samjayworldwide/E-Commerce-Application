using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.WebApi.Dtos.Request;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class CreateProductDto
{
    public required string Name { get; set; }
    
    public required string Description { get; set; }
    
    public decimal Price { get; set; }
    
    public int Quantity { get; set; }
    
    public Category Category { get; set; }
    
    public required IFormFile Image { get; set; }
}