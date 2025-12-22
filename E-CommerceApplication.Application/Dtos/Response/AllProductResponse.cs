using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.Application.Dtos.Response;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class AllProductResponse
{
    public Guid Id { get; set; }
    
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; } = decimal.Zero;
    
    public string ImageUrl { get; set; } = string.Empty;

    public Category Category { get; set; }
}