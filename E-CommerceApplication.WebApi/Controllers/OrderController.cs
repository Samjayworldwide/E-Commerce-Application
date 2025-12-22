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
[Route("/api/order")]
[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class OrderController(IOrderService orderService) : ControllerBase
{
    [Authorize(Roles = "User")]
    [HttpPost("create-order")]
    [Produces(typeof(ApiResponse<string>))]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto createOrderDto)
    {
        var createOrderCommand = createOrderDto.MapToCreateOrderCommand();

        var result = await orderService.CreateAndProcessOrder(User, createOrderCommand);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<string>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successApiResponse = ApiResponse<string>.Success(result.Message, result.ResponseTime);

        return Ok(successApiResponse);
    }

    [Authorize(Roles = "User")]
    [HttpGet("get-all-user-orders/{pageNumber:int}/{pageSize:int}")]
    [Produces(typeof(ApiResponse<List<AllOrderResponse>>))]
    public async Task<IActionResult> GetUserOrders(int pageNumber, int pageSize)
    {
        var result = await orderService.GetAllUserOrders(User, pageNumber, pageSize);

        if (!result.IsSuccessful)
        {
            var errorResponse =
                ApiResponse<List<AllOrderResponse>>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorResponse);
        }

        var successResponse =
            ApiResponse<List<AllOrderResponse>>.Success(result.Message, result.Value!, result.ResponseTime);

        return Ok(successResponse);
    }
}