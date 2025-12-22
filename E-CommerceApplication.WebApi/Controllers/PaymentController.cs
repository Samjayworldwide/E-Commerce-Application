using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Application.Interfaces;
using E_CommerceApplication.Infrastructure.PaystackInfrastructure.Interface;
using E_CommerceApplication.WebApi.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_CommerceApplication.WebApi.Controllers;

[ApiController]
[Route("/api/payment")]
[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class PaymentController(IPaymentService paymentService, IPaystackService paystackService) : ControllerBase
{
    [Authorize(Roles = "User")]
    [HttpGet("get-all-user-orders/{pageNumber:int}/{pageSize:int}")]
    [Produces(typeof(ApiResponse<List<AllPaymentResponse>>))]
    public async Task<IActionResult> GetAllUserPayment(int pageNumber, int pageSize)
    {
        var result = await paymentService.GetAllUserPaymentHistory(User, pageNumber, pageSize);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<List<AllPaymentResponse>>.Error(result.Message, result.ValidationErrors,
                    result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successApiResponse =
            ApiResponse<List<AllPaymentResponse>>.Success(result.Message, result.Value!, result.ResponseTime);

        return Ok(successApiResponse);
    }

    [AllowAnonymous]
    [HttpGet("callback")]
    public async Task<IActionResult> PaymentCallBack([FromQuery] Guid paymentId)
    {
        var operationResult = await paystackService.PaymentVerification(paymentId);

        if (!operationResult.IsSuccess)
            return BadRequest(operationResult.Error);

        return Ok(operationResult.Value);
    }
}