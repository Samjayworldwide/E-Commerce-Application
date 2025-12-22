using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.WebApi.Dtos.Request;

namespace E_CommerceApplication.WebApi.Mappers;

public static class OrderMapper
{
    public static CreateOrderCommand MapToCreateOrderCommand(this CreateOrderDto createOrderDto)
    {
        return new CreateOrderCommand
        {
            CustomerPhoneNumber = createOrderDto.CustomerPhoneNumber,
            ShippingAddress = createOrderDto.ShippingAddress,
            ShippingCity = createOrderDto.ShippingCity,
            ShippingCountry = createOrderDto.ShippingCountry,
            ShippingState = createOrderDto.ShippingState,
            TotalAmount = createOrderDto.TotalAmount
        };
    }
}