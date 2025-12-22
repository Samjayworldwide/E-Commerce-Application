using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using E_CommerceApplication.Application.Common;
using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Application.Extensions;
using E_CommerceApplication.Application.Interfaces;
using E_CommerceApplication.Infrastructure.CachingInfrastructure;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using Microsoft.Extensions.Logging;
using SharedKernel.Extensions;

namespace E_CommerceApplication.Application.Implementations;

[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class PaymentService(
    IPaymentRepository paymentRepository,
    IUserRepository userRepository,
    ILogger<PaymentService> logger,
    IHybridCachingService hybridCachingService) : IPaymentService
{
    public async Task<Result<List<AllPaymentResponse>>> GetAllUserPaymentHistory(ClaimsPrincipal claimsPrincipal,
        int pageNumber = 1, int pageSize = 10)
    {
        var email = claimsPrincipal.FindFirst(ClaimTypes.Email)?.Value;

        if (string.IsNullOrEmpty(email))
            return Result<List<AllPaymentResponse>>.Failure("An unexpected error occurred");

        var user = await userRepository.GetByEmailAsync(email);

        if (user == null)
            return Result<List<AllPaymentResponse>>.Failure("User with email not found");

        var cacheKey = $"{AppExtension.UserPaymentCacheKey}{user.Id}:p={pageNumber}:s={pageSize}";

        var tag = $"{AppExtensions.UserPaymentTag}{user.Id}";

        return (await hybridCachingService.GetOrSetAsync(cacheKey, async () =>
        {
            logger.LogInformation("Cache miss for payment");

            var payment = await paymentRepository.GetAllUserPaymentsAsync(user.Id, pageNumber, pageSize);

            var allPaymentResponse = payment.Select(x => new AllPaymentResponse
            {
                Amount = x.Amount,
                CustomerEmail = x.CustomerEmail,
                PaymentStatus = x.PaymentStatus
            }).ToList();

            return Result<List<AllPaymentResponse>>.Success(allPaymentResponse, "All payments retrieved successfully");
        }, tags:[tag]))!;
    }
}