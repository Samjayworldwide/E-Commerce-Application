using System.Security.Claims;
using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.Application.Common;
using E_CommerceApplication.Application.Dtos.Response;

namespace E_CommerceApplication.Application.Interfaces;

public interface ICartService
{
    Task<Result<string>> AddToCart(ClaimsPrincipal claimsPrincipal, AddToCartCommand addToCartCommand);

    Task<Result<CartResponse>> GetUserCartItems(ClaimsPrincipal claimsPrincipal);

    Task<Result<string>> RemoveFromCart(ClaimsPrincipal claimsPrincipal, Guid cartItemId);
}