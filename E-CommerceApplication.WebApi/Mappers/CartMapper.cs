using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.WebApi.Dtos.Request;

namespace E_CommerceApplication.WebApi.Mappers;

public static class CartMapper
{
    public static AddToCartCommand MapToAddToCartCommand(this AddToCartDto addToCartDto)
    {
        return new AddToCartCommand
        {
            ProductId = addToCartDto.ProductId,
            Quantity = addToCartDto.Quantity,
        };
    }
}