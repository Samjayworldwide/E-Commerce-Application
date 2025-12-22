using System.Security.Claims;
using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.Application.Common;
using E_CommerceApplication.Application.Dtos.Response;

namespace E_CommerceApplication.Application.Interfaces;

public interface IOrderService
{
    Task<Result<string>> CreateAndProcessOrder(ClaimsPrincipal claimsPrincipal, CreateOrderCommand createOrderCommand);

    Task<Result<List<AllOrderResponse>>> GetAllUserOrders(ClaimsPrincipal claimsPrincipal, int pageNumber = 1,
        int pageSize = 10);
    
    Task<Result<OrderResponse>> GetOrderById(ClaimsPrincipal claimsPrincipal, Guid orderId);
}