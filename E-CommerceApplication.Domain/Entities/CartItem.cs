using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.Domain.Entities;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Local")]
public class CartItem : BaseEntity
{
    public Guid Id { get; private set; }

    public Guid CartId { get; private set; }

    public Cart? Cart { get; private set; }

    public Guid ProductId { get; private set; }

    public Product? Product { get; private set; }

    public int Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public CartStatus CartStatus { get; private set; }

    public Guid? OrderId { get; private set; }

    public Order? Order { get; private set; }

    public static CartItem CreateCartItem(Guid cartId, Guid productId, decimal unitPrice, int quantity)
    {
        return new CartItem
        {
            CartId = cartId,
            ProductId = productId,
            UnitPrice = unitPrice,
            Quantity = quantity,
            CartStatus = CartStatus.Uncleared,
            CreatedOn = DateTime.UtcNow.AddHours(1)
        };
    }

    public void IncreaseQuantity(int quantity)
    {
        Quantity += quantity;
    }

    public void SetOrderId(Guid orderId)
    {
        OrderId = orderId;
    }

    public void SetCartStatus(CartStatus cartStatus)
    {
        CartStatus = cartStatus;
    }
}