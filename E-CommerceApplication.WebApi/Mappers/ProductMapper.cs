using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.WebApi.Dtos.Request;

namespace E_CommerceApplication.WebApi.Mappers;

public static class ProductMapper
{
    public static CreateProductCommand MapToCreateProductCommand(this CreateProductDto createProductDto)
    {
        return new CreateProductCommand
        {
            Category = createProductDto.Category,
            Description = createProductDto.Description,
            Name = createProductDto.Name,
            Price = createProductDto.Price,
            Quantity = createProductDto.Quantity,
            Image = createProductDto.Image
        };
    }

    public static UpdateProductCommand MapToUpdateProductCommand(this UpdateProductDto updateProductDto)
    {
        return new UpdateProductCommand
        {
            Category = updateProductDto.Category,
            Description = updateProductDto.Description,
            Name = updateProductDto.Name,
            Price = updateProductDto.Price,
            Quantity = updateProductDto.Quantity,
        };
    }
}