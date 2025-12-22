using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.Application.Common;
using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Application.Extensions;
using E_CommerceApplication.Application.Interfaces;
using E_CommerceApplication.Application.Validators;
using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;
using E_CommerceApplication.Infrastructure.CachingInfrastructure;
using E_CommerceApplication.Infrastructure.Models;
using E_CommerceApplication.Infrastructure.Options;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Publisher;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace E_CommerceApplication.Application.Implementations;

[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class OrderService(
    IOptions<ServiceBusSettings> serviceBusOptions,
    IUserRepository userRepository,
    ICartRepository cartRepository,
    IOrderRepository orderRepository,
    IServiceBusPublisher serviceBusPublisher,
    IHybridCachingService hybridCachingService,
    ILogger<OrderService> logger,
    IUnitOfWork unitOfWork) : IOrderService
{
    private readonly ServiceBusSettings _serviceBusSettings =
        serviceBusOptions.Value ?? throw new ArgumentNullException(nameof(serviceBusOptions));

    public async Task<Result<string>> CreateAndProcessOrder(ClaimsPrincipal claimsPrincipal,
        CreateOrderCommand createOrderCommand)
    {
        var validationResult = await new CreateOrderCommandValidator().ValidateAsync(createOrderCommand);

        if (!validationResult.IsValid)
        {
            var validationErrors = validationResult.Errors.Select(x => x.ErrorMessage).ToList();

            return Result<string>.ValidationFailure("Validation Errors", validationErrors);
        }

        var email = claimsPrincipal.FindFirst(ClaimTypes.Email)?.Value;

        if (string.IsNullOrEmpty(email))
            return Result<string>.Failure("Email not found in claims");

        await using var transaction = await unitOfWork.BeginTransaction();

        try
        {
            var user = await userRepository.GetByEmailAsync(email);

            if (user is null)
                return Result<string>.Failure("User with given email not found");

            var cart = await cartRepository.GetCartAndCartItemsAndProductByUserId(user.Id);

            if (cart is null)
                return Result<string>.Failure("User cart cannot be retrieved");

            var cartItems = cart.CartItems.Where(x => x.CartStatus == CartStatus.Uncleared);

            var cartItemsList = cartItems.ToList();

            var invalidItem = cartItemsList
                .FirstOrDefault(ci => ci.Product!.Quantity < ci.Quantity);

            if (invalidItem != null)
                return Result<string>.Failure(
                    $"Unfortunately the quantity for {invalidItem.Product!.Name} is more than what we have in stock");

            var totalAmount = cartItemsList.Sum(x => x.Quantity * x.UnitPrice);

            if (createOrderCommand.TotalAmount != totalAmount)
                return Result<string>.Failure(
                    $"Total amount does not match the total amount in the cart {totalAmount}");

            var order = Order.CreateNewOrder(user.Id, totalAmount, user.Email, user.FirstName,
                user.LastName, createOrderCommand.CustomerPhoneNumber, createOrderCommand.ShippingCountry,
                createOrderCommand.ShippingState, createOrderCommand.ShippingCity, createOrderCommand.ShippingAddress);

            foreach (var item in cartItemsList)
            {
                item.SetOrderId(order.Id);
            }

            order.AddCartItems(cartItemsList);

            user.Orders.Add(order);

            await orderRepository.InsertOrderAsync(order);

            var isSaved = await unitOfWork.SaveChangesAsync();

            await transaction.CommitAsync();

            await hybridCachingService.RemoveByTagAsync([$"{AppExtension.UserOrderTag}{user.Id}"]);

            var paymentDetails = new PaymentDetails
            {
                Amount = totalAmount,
                Email = user.Email,
                OrderId = order.Id,
                UserId = user.Id
            };

            await serviceBusPublisher.PushToServiceBusQueueAsync(paymentDetails, _serviceBusSettings.PaymentQueueName);

            return !isSaved
                ? Result<string>.Failure("Unable to create order at the moment")
                : Result<string>.Success(
                    "Order and payment is processing. You will be notified of the status of this order");
        }
        catch
        {
            await transaction.RollbackAsync();

            throw;
        }
    }

    public async Task<Result<List<AllOrderResponse>>> GetAllUserOrders(ClaimsPrincipal claimsPrincipal,
        int pageNumber = 1,
        int pageSize = 10)
    {
        var email = claimsPrincipal.FindFirst(ClaimTypes.Email)?.Value;

        if (string.IsNullOrEmpty(email))
            return Result<List<AllOrderResponse>>.Failure("Email not found in claims");

        var user = await userRepository.GetByEmailAsync(email);

        if (user is null)
            return Result<List<AllOrderResponse>>.Failure("User with given email address not found");

        var cacheKey = $"{AppExtension.UserOrderCacheKey}{user.Id}p={pageNumber}:s={pageSize}";

        var tag = $"{AppExtension.UserOrderTag}{user.Id}";

        return (await hybridCachingService.GetOrSetAsync(cacheKey, async () =>
        {
            logger.LogInformation("Cache miss for order. Fetching from the database.");

            var orders = await orderRepository.GetAllUserOrdersAsync(user.Id, pageNumber, pageSize);

            var allOrderResponse = orders.Select(x => new AllOrderResponse
            {
                Id = x.Id,
                TotalAmount = x.TotalAmount,
                CustomerEmail = x.CustomerEmail,
                CancelledAt = x.CancelledAt,
                CustomerFirstname = x.CustomerFirstname,
                CustomerLastname = x.CustomerLastname,
                CustomerPhoneNumber = x.CustomerPhoneNumber,
                OrderStatus = x.OrderStatus,
                PaidAt = x.PaidAt,
                ShippingCountry = x.ShippingCountry,
                ShippingState = x.ShippingState,
                ShippingCity = x.ShippingCity,
                ShippingAddress = x.ShippingAddress,
                CartItems =
                [
                    ..x.CartItems.Select(ci => new CartItemResponse
                    {
                        CartItemId = ci.Id,
                        LineTotal = ci.UnitPrice * ci.Quantity,
                        ProductDescription = ci.Product!.Description,
                        ProductName = ci.Product.Name,
                        ProductUnitPrice = ci.UnitPrice,
                        Quantity = ci.Quantity,
                    })
                ]
            }).ToList();

            return Result<List<AllOrderResponse>>.Success(allOrderResponse, "Order retrieved successfully");
        }, tags: [tag]))!;
    }

    public async Task<Result<OrderResponse>> GetOrderById(ClaimsPrincipal claimsPrincipal, Guid orderId)
    {
        var email = claimsPrincipal.FindFirst(ClaimTypes.Email)?.Value;

        if (string.IsNullOrEmpty(email))
            return Result<OrderResponse>.Failure("Email not found in claims");

        var user = await userRepository.GetByEmailWithOrdersAsync(email);

        if (user is null)
            return Result<OrderResponse>.Failure("User with given email address not found");

        var order = user.Orders.FirstOrDefault(x => x.Id == orderId);

        if (order is null)
            return Result<OrderResponse>.Failure("Order with given id not found");

        var orderResponse = new OrderResponse
        {
            TotalAmount = order.TotalAmount,
            CustomerEmail = order.CustomerEmail,
            CustomerFirstname = order.CustomerFirstname,
            CustomerLastname = order.CustomerLastname,
            CustomerPhoneNumber = order.CustomerPhoneNumber,
            ShippingCountry = order.ShippingCountry,
            ShippingCity = order.ShippingCity,
            ShippingState = order.ShippingState,
            ShippingAddress = order.ShippingAddress,
            OrderStatus = order.OrderStatus,
            PaidAt = order.PaidAt,
            CancelledAt = order.CancelledAt,
            CartItems =
            [
                ..order.CartItems.Select(ci => new CartItemResponse
                {
                    CartItemId = ci.Id,
                    LineTotal = ci.UnitPrice * ci.Quantity,
                    ProductDescription = ci.Product!.Description,
                    ProductName = ci.Product.Name,
                    ProductUnitPrice = ci.UnitPrice,
                    Quantity = ci.Quantity,
                })
            ]
        };

        return Result<OrderResponse>.Success(orderResponse, "Order retrieved successfully");
    }
}