using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Domain.Enumerations;
using Microsoft.AspNetCore.Http;

namespace E_CommerceApplication.Application.Commands;

[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class CreateProductCommand
{
    public required string Name { get; set; }
    
    public required string Description { get; set; }
    
    public decimal Price { get; set; }
    
    public int Quantity { get; set; }
    
    public Category Category { get; set; }
    
    public required IFormFile Image { get; set; }
}