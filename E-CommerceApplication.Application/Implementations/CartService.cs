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
using E_CommerceApplication.Infrastructure.Repositories.Interface;

namespace E_CommerceApplication.Application.Implementations;

[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class CartService(
    ICartRepository cartRepository,
    IHybridCachingService hybridCachingService,
    IProductRepository productRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork) : ICartService
{
    public async Task<Result<string>> AddToCart(ClaimsPrincipal claimsPrincipal, AddToCartCommand addToCartCommand)
    {
        var validationResult = await new AddToCartCommandValidator().ValidateAsync(addToCartCommand);

        if (!validationResult.IsValid)
        {
            var validationErrors = validationResult.Errors.Select(x => x.ErrorMessage).ToList();

            return Result<string>.ValidationFailure("Validation error", validationErrors);
        }

        var email = claimsPrincipal.FindFirst(ClaimTypes.Email)?.Value;

        if (string.IsNullOrEmpty(email))
            return Result<string>.Failure("Email claim not found");

        await using var transaction = await unitOfWork.BeginTransaction();

        try
        {
            var user = await userRepository.GetByEmailAsync(email);

            if (user is null)
                return Result<string>.Failure("User with email not found");

            var cart = await cartRepository.GetCartByUserId(user.Id);

            if (cart is null)
            {
                cart = Cart.CreateNewCart(user.Id);

                await cartRepository.InsertCartAsync(cart);
            }

            var product = await productRepository.GetByIdAsync(addToCartCommand.ProductId);

            if (product is null)
                return Result<string>.Failure("Product not found with given identifier");

            if (product.Quantity < addToCartCommand.Quantity)
                return Result<string>.Failure($"Quantity provided for {product.Name} exceeds what is in stock");

            var existingCartItem = cart.CartItems
                .FirstOrDefault(x => x.ProductId == addToCartCommand.ProductId && x.CartStatus == CartStatus.Uncleared);

            if (existingCartItem is not null)
            {
                existingCartItem.IncreaseQuantity(addToCartCommand.Quantity);
            }
            else
            {
                var cartItem = CartItem.CreateCartItem(cart.Id, product.Id, product.Price, addToCartCommand.Quantity);

                cart.CartItems.Add(cartItem);
            }

            var isUpdated = await unitOfWork.SaveChangesAsync();

            if (!isUpdated)
                return Result<string>.Failure("Unable to add to the cart at the moment");

            await transaction.CommitAsync();

            await InvalidateUserCartCache(user);

            return Result<string>.Success("Item added to cart successfully");
        }
        catch
        {
            await transaction.RollbackAsync();

            throw;
        }
    }

    public async Task<Result<CartResponse>> GetUserCartItems(ClaimsPrincipal claimsPrincipal)
    {
        var email = claimsPrincipal.FindFirst(ClaimTypes.Email)?.Value;

        if (string.IsNullOrEmpty(email))
            return Result<CartResponse>.Failure("Email claim not found");

        var user = await userRepository.GetByEmailAsync(email);

        if (user is null)
            return Result<CartResponse>.Failure("User with given email address not found");

        var cacheKey = $"{AppExtension.UserCartCacheKey}{user.Id}";

        return (await hybridCachingService.GetOrSetAsync(cacheKey, async () =>
        {
            var cart = await cartRepository.GetCartAndCartItemsAndProductByUserId(user.Id);

            if (cart is null)
                return Result<CartResponse>.Success("Cart has not been created");

            var cartItems = cart.CartItems.Where(x => x.CartStatus == CartStatus.Uncleared);

            var cartItemResponses = cartItems.Select(x => new CartItemResponse
            {
                CartItemId = x.Id,
                ProductDescription = x.Product!.Description,
                ProductName = x.Product.Name,
                ProductUnitPrice = x.UnitPrice,
                Quantity = x.Quantity,
                LineTotal = x.UnitPrice * x.Quantity
            }).ToList();

            var cartResponse = new CartResponse
            {
                TotalPrice = cartItemResponses.Sum(x => x.LineTotal),
                CartItemResponses = cartItemResponses
            };

            return Result<CartResponse>.Success(cartResponse, "Cart retrieved successfully");
        }))!;
    }

    public async Task<Result<string>> RemoveFromCart(ClaimsPrincipal claimsPrincipal, Guid cartItemId)
    {
        var email = claimsPrincipal.FindFirst(ClaimTypes.Email)?.Value;

        if (string.IsNullOrEmpty(email))
            return Result<string>.Failure("Email claim not found");

        await using var transaction = await unitOfWork.BeginTransaction();

        try
        {
            var user = await userRepository.GetByEmailAsync(email);

            if (user is null)
                return Result<string>.Failure("User not found");

            var cart = await cartRepository.GetCartByUserId(user.Id);

            if (cart is null)
                return Result<string>.Failure("Cart not found");

            var cartItem = cart.CartItems
                .FirstOrDefault(x => x.Id == cartItemId);

            if (cartItem is null)
                return Result<string>.Failure("Cart item not found");

            if (cartItem.CartStatus != CartStatus.Uncleared)
                return Result<string>.Failure("Cannot remove a paid item");

            cart.CartItems.Remove(cartItem);

            var isUpdated = await unitOfWork.SaveChangesAsync();

            if (!isUpdated)
                return Result<string>.Failure("Unable to remove item");

            await transaction.CommitAsync();

            await InvalidateUserCartCache(user);

            return Result<string>.Success("Item removed from cart");
        }
        catch
        {
            await transaction.RollbackAsync();

            throw;
        }
    }

    private async Task InvalidateUserCartCache(User user)
    {
        var cacheKey = $"{AppExtension.UserCartCacheKey}{user.Id}";

        await hybridCachingService.RemoveAsync(cacheKey);
    }
}