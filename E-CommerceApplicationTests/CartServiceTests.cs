using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.Application.Common;
using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Application.Implementations;
using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;
using E_CommerceApplication.Infrastructure.CachingInfrastructure;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using Moq;

namespace E_CommerceApplicationTests;

[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class CartServiceTests
{
    private readonly Mock<ICartRepository> _cartRepoMock = new();
    private readonly Mock<IHybridCachingService> _cacheMock = new();
    private readonly Mock<IProductRepository> _productRepoMock = new();
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();

    private CartService CreateService()
    {
        return new CartService(
            _cartRepoMock.Object,
            _cacheMock.Object,
            _productRepoMock.Object,
            _userRepoMock.Object,
            _uowMock.Object
        );
    }

    private static ClaimsPrincipal CreateClaimsPrincipal(string? email = "user@example.com")
    {
        var identity = new ClaimsIdentity();

        if (!string.IsNullOrEmpty(email))
        {
            identity.AddClaim(new Claim(ClaimTypes.Email, email));
        }

        return new ClaimsPrincipal(identity);
    }

    private static User CreateUser(Guid? id = null, string email = "user@example.com")
    {
        var user = User.Create("First", "Last", email, "pwd", Roles.User);

        if (id.HasValue) typeof(User).GetProperty("Id")!.SetValue(user, id.Value);

        return user;
    }

    private static Product CreateProduct(Guid? id = null, string name = "ProdA", decimal price = 10m, int qty = 5)
    {
        var p = Product.CreateNewProduct(name, "Desc", price, qty, Category.Electronics, "http://img");

        if (id.HasValue) typeof(Product).GetProperty("Id")!.SetValue(p, id.Value);

        return p;
    }

    private static Cart CreateCart(Guid userId)
    {
        var cart = Cart.CreateNewCart(userId);

        return cart;
    }

    [Fact]
    public async Task AddToCart_ReturnsValidationFailure_WhenInputInvalid()
    {
        var service = CreateService();

        var principal = CreateClaimsPrincipal();

        var cmd = new AddToCartCommand { ProductId = Guid.Empty, Quantity = 0 };

        var result = await service.AddToCart(principal, cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Validation error", result.Message);

        Assert.NotEmpty(result.ValidationErrors);
    }

    [Fact]
    public async Task AddToCart_Fails_WhenEmailClaimMissing()
    {
        var service = CreateService();

        var principal = CreateClaimsPrincipal(null);

        var cmd = new AddToCartCommand { ProductId = Guid.NewGuid(), Quantity = 1 };

        var result = await service.AddToCart(principal, cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Email claim not found", result.Message);
    }

    [Fact]
    public async Task AddToCart_Fails_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByEmailAsync("user@example.com")).ReturnsAsync((User?)null);

        var service = CreateService();

        var principal = CreateClaimsPrincipal();

        var cmd = new AddToCartCommand { ProductId = Guid.NewGuid(), Quantity = 1 };

        var result = await service.AddToCart(principal, cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("User with email not found", result.Message);
    }

    [Fact]
    public async Task AddToCart_Fails_WhenProductNotFound()
    {
        var user = CreateUser(Guid.NewGuid());

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        _cartRepoMock.Setup(r => r.GetCartByUserId(user.Id)).ReturnsAsync(CreateCart(user.Id));

        _productRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Product?)null);

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var cmd = new AddToCartCommand { ProductId = Guid.NewGuid(), Quantity = 1 };

        var result = await service.AddToCart(principal, cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Product not found with given identifier", result.Message);
    }

    [Fact]
    public async Task AddToCart_Fails_WhenQuantityExceedsStock()
    {
        var user = CreateUser(Guid.NewGuid());

        var product = CreateProduct(qty: 2);

        var cart = CreateCart(user.Id);

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        _cartRepoMock.Setup(r => r.GetCartByUserId(user.Id)).ReturnsAsync(cart);

        _productRepoMock.Setup(r => r.GetByIdAsync(product.Id)).ReturnsAsync(product);

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var cmd = new AddToCartCommand { ProductId = product.Id, Quantity = 5 };

        var result = await service.AddToCart(principal, cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal($"Quantity provided for {product.Name} exceeds what is in stock", result.Message);
    }

    [Fact]
    public async Task AddToCart_Fails_WhenSaveChangesReturnsFalse()
    {
        var user = CreateUser(Guid.NewGuid());

        var product = CreateProduct(qty: 10);

        var cart = CreateCart(user.Id);

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        _cartRepoMock.Setup(r => r.GetCartByUserId(user.Id)).ReturnsAsync(cart);

        _productRepoMock.Setup(r => r.GetByIdAsync(product.Id)).ReturnsAsync(product);

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(false);

        _uowMock.Setup(u => u.BeginTransaction())
            .ReturnsAsync(Mock.Of<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction>());

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var cmd = new AddToCartCommand { ProductId = product.Id, Quantity = 3 };

        var result = await service.AddToCart(principal, cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Unable to add to the cart at the moment", result.Message);
    }

    [Fact]
    public async Task AddToCart_Succeeds_AndInvalidatesCache()
    {
        var user = CreateUser(Guid.NewGuid());

        var product = CreateProduct(qty: 10);

        var cart = CreateCart(user.Id);

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        _cartRepoMock.Setup(r => r.GetCartByUserId(user.Id)).ReturnsAsync(cart);

        _productRepoMock.Setup(r => r.GetByIdAsync(product.Id)).ReturnsAsync(product);

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(true);

        _uowMock.Setup(u => u.BeginTransaction())
            .ReturnsAsync(Mock.Of<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction>());

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var cmd = new AddToCartCommand { ProductId = product.Id, Quantity = 2 };

        var result = await service.AddToCart(principal, cmd);

        Assert.True(result.IsSuccessful);

        Assert.Equal("Item added to cart successfully", result.Message);

        var expectedCacheKey = $"{E_CommerceApplication.Application.Extensions.AppExtension.UserCartCacheKey}{user.Id}";

        _cacheMock.Verify(c => c.RemoveAsync(expectedCacheKey), Times.Once);
    }

    [Fact]
    public async Task GetUserCartItems_Fails_WhenEmailMissing()
    {
        var service = CreateService();

        var principal = CreateClaimsPrincipal(null);

        var result = await service.GetUserCartItems(principal);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Email claim not found", result.Message);
    }

    [Fact]
    public async Task GetUserCartItems_Fails_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByEmailAsync("user@example.com")).ReturnsAsync((User?)null);

        var service = CreateService();

        var principal = CreateClaimsPrincipal();

        var result = await service.GetUserCartItems(principal);

        Assert.False(result.IsSuccessful);

        Assert.Equal("User with given email address not found", result.Message);
    }

    [Fact]
    public async Task GetUserCartItems_Succeeds_WhenCartNotCreated_ReturnsMessageOnly()
    {
        var user = CreateUser(Guid.NewGuid());

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        _cartRepoMock.Setup(r => r.GetCartAndCartItemsAndProductByUserId(user.Id)).ReturnsAsync((Cart?)null);

        _cacheMock.Setup(c => c.GetOrSetAsync(
                It.IsAny<string>(),
                It.IsAny<Func<Task<Result<CartResponse>>>>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<List<string>?>()))
            .Returns<string, Func<Task<Result<CartResponse>>>, TimeSpan?, List<string>?>(async (_, factory, _, _) =>
                await factory());

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var result = await service.GetUserCartItems(principal);

        Assert.True(result.IsSuccessful);

        Assert.Equal("Cart has not been created", result.Message);

        Assert.Null(result.Value);
    }

    [Fact]
    public async Task GetUserCartItems_Succeeds_OnCacheMiss()
    {
        var user = CreateUser(Guid.NewGuid());

        var product = CreateProduct(price: 5m, qty: 10);

        var cart = CreateCart(user.Id);

        var cartItem = CartItem.CreateCartItem(cart.Id, product.Id, product.Price, 2);

        typeof(CartItem).GetProperty("Product")!.SetValue(cartItem, product);

        cart.CartItems.Add(cartItem);

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        _cartRepoMock.Setup(r => r.GetCartAndCartItemsAndProductByUserId(user.Id)).ReturnsAsync(cart);

        _cacheMock.Setup(c => c.GetOrSetAsync(
                It.IsAny<string>(),
                It.IsAny<Func<Task<Result<CartResponse>>>>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<List<string>?>()))
            .Returns<string, Func<Task<Result<CartResponse>>>, TimeSpan?, List<string>?>(async (_, factory, _, _) =>
                await factory());

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var result = await service.GetUserCartItems(principal);

        Assert.True(result.IsSuccessful);

        Assert.Equal("Cart retrieved successfully", result.Message);

        Assert.NotNull(result.Value);

        Assert.Equal(product.Price * 2, result.Value!.TotalPrice);

        Assert.Single(result.Value.CartItemResponses);
    }

    [Fact]
    public async Task GetUserCartItems_UsesCacheHit_WhenProvided()
    {
        var user = CreateUser(Guid.NewGuid());

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        var cached = Result<CartResponse>.Success(new CartResponse
        {
            TotalPrice = 10m,
            CartItemResponses =
            [
                new CartItemResponse
                {
                    CartItemId = Guid.NewGuid(),
                    ProductName = "Cached",
                    ProductDescription = "Desc",
                    ProductUnitPrice = 5m,
                    Quantity = 2,
                    LineTotal = 10m
                }
            ]
        }, "Cart retrieved successfully");

        _cacheMock.Setup(c => c.GetOrSetAsync(
                It.IsAny<string>(),
                It.IsAny<Func<Task<Result<CartResponse>>>>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<List<string>?>()))
            .ReturnsAsync(cached);

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var result = await service.GetUserCartItems(principal);

        Assert.True(result.IsSuccessful);

        Assert.Equal("Cart retrieved successfully", result.Message);

        Assert.NotNull(result.Value);

        _cartRepoMock.Verify(r => r.GetCartAndCartItemsAndProductByUserId(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task RemoveFromCart_Fails_WhenEmailMissing()
    {
        var service = CreateService();

        var principal = CreateClaimsPrincipal(null);

        var result = await service.RemoveFromCart(principal, Guid.NewGuid());

        Assert.False(result.IsSuccessful);

        Assert.Equal("Email claim not found", result.Message);
    }

    [Fact]
    public async Task RemoveFromCart_Fails_WhenUserNotFound()
    {
        _userRepoMock.Setup(r => r.GetByEmailAsync("user@example.com")).ReturnsAsync((User?)null);

        var service = CreateService();

        var principal = CreateClaimsPrincipal();

        var result = await service.RemoveFromCart(principal, Guid.NewGuid());

        Assert.False(result.IsSuccessful);

        Assert.Equal("User not found", result.Message);
    }

    [Fact]
    public async Task RemoveFromCart_Fails_WhenCartNotFound()
    {
        var user = CreateUser(Guid.NewGuid());

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        _cartRepoMock.Setup(r => r.GetCartByUserId(user.Id)).ReturnsAsync((Cart?)null);

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var result = await service.RemoveFromCart(principal, Guid.NewGuid());

        Assert.False(result.IsSuccessful);

        Assert.Equal("Cart not found", result.Message);
    }

    [Fact]
    public async Task RemoveFromCart_Fails_WhenCartItemNotFound()
    {
        var user = CreateUser(Guid.NewGuid());

        var cart = CreateCart(user.Id);

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        _cartRepoMock.Setup(r => r.GetCartByUserId(user.Id)).ReturnsAsync(cart);

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var result = await service.RemoveFromCart(principal, Guid.NewGuid());

        Assert.False(result.IsSuccessful);

        Assert.Equal("Cart item not found", result.Message);
    }

    [Fact]
    public async Task RemoveFromCart_Fails_WhenItemIsPaid()
    {
        var user = CreateUser(Guid.NewGuid());

        var cart = CreateCart(user.Id);

        var item = CartItem.CreateCartItem(cart.Id, Guid.NewGuid(), 2m, 1);

        typeof(CartItem).GetProperty("CartStatus")!.SetValue(item, CartStatus.Cleared);

        cart.CartItems.Add(item);

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        _cartRepoMock.Setup(r => r.GetCartByUserId(user.Id)).ReturnsAsync(cart);

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var result = await service.RemoveFromCart(principal, item.Id);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Cannot remove a paid item", result.Message);
    }

    [Fact]
    public async Task RemoveFromCart_Fails_WhenSaveChangesReturnsFalse()
    {
        var user = CreateUser(Guid.NewGuid());

        var cart = CreateCart(user.Id);

        var item = CartItem.CreateCartItem(cart.Id, Guid.NewGuid(), 2m, 1);

        cart.CartItems.Add(item);

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        _cartRepoMock.Setup(r => r.GetCartByUserId(user.Id)).ReturnsAsync(cart);

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(false);

        _uowMock.Setup(u => u.BeginTransaction())
            .ReturnsAsync(Mock.Of<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction>());

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var result = await service.RemoveFromCart(principal, item.Id);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Unable to remove item", result.Message);
    }

    [Fact]
    public async Task RemoveFromCart_Succeeds_AndInvalidatesCache()
    {
        var user = CreateUser(Guid.NewGuid());

        var cart = CreateCart(user.Id);

        var item = CartItem.CreateCartItem(cart.Id, Guid.NewGuid(), 2m, 1);

        cart.CartItems.Add(item);

        _userRepoMock.Setup(r => r.GetByEmailAsync(user.Email)).ReturnsAsync(user);

        _cartRepoMock.Setup(r => r.GetCartByUserId(user.Id)).ReturnsAsync(cart);

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(true);

        _uowMock.Setup(u => u.BeginTransaction())
            .ReturnsAsync(Mock.Of<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction>());

        var service = CreateService();

        var principal = CreateClaimsPrincipal(user.Email);

        var result = await service.RemoveFromCart(principal, item.Id);

        Assert.True(result.IsSuccessful);

        Assert.Equal("Item removed from cart", result.Message);

        var expectedCacheKey = $"{E_CommerceApplication.Application.Extensions.AppExtension.UserCartCacheKey}{user.Id}";

        _cacheMock.Verify(c => c.RemoveAsync(expectedCacheKey), Times.Once);
    }
}