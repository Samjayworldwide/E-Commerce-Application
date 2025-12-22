using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Application.Interfaces;
using E_CommerceApplication.WebApi.Dtos.Request;
using E_CommerceApplication.WebApi.Mappers;
using E_CommerceApplication.WebApi.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_CommerceApplication.WebApi.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize]
[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class CartController(ICartService cartService) : ControllerBase
{
    [HttpPost("add-to-cart")]
    [Produces(typeof(ApiResponse<string>))]
    public async Task<IActionResult> AddToUserCart([FromBody] AddToCartDto addToCartDto)
    {
        var addToCartCommand = addToCartDto.MapToAddToCartCommand();

        var result = await cartService.AddToCart(User, addToCartCommand);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<string>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successApiResponse = ApiResponse<string>.Success(result.Message, result.ResponseTime);

        return Ok(successApiResponse);
    }

    [HttpPost("remove-from-cart/{cartItemId:guid:required}")]
    [Produces(typeof(ApiResponse<string>))]
    public async Task<IActionResult> RemoveFromUserCart(Guid cartItemId)
    {
        var result = await cartService.RemoveFromCart(User, cartItemId);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<string>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successApiResponse = ApiResponse<string>.Success(result.Message, result.ResponseTime);

        return Ok(successApiResponse);
    }

    [HttpGet("get-user-cart-items")]
    [Produces(typeof(ApiResponse<CartResponse>))]
    public async Task<IActionResult> GetUserCart()
    {
        var result = await cartService.GetUserCartItems(User);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<CartResponse>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successApiResponse =
            ApiResponse<CartResponse>.Success(result.Message, result.Value!, result.ResponseTime);

        return Ok(successApiResponse);
    }
}