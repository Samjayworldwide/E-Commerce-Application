using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Domain.Entities;

namespace E_CommerceApplication.Application.Mappers;

public static class ProductMapper
{
    public static ProductResponse MapToProductResponse(Product product)
    {
        return new ProductResponse
        {
            Category = product.Category,
            Description = product.Description,
            Name = product.Name,
            ImageUrl = product.ImageUrl,
            Price = product.Price,
        };
    }

    public static AllProductResponse MapToAllProductResponse(Product product)
    {
        return new AllProductResponse
        {
            Category = product.Category,
            Description = product.Description,
            Name = product.Name,
            Price = product.Price,
            ImageUrl = product.ImageUrl,
            Id = product.Id
        };
    }
}