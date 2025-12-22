using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.Domain.Entities;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Local")]
public class Order : BaseEntity
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Payment? Payment { get; private set; }

    public User? User { get; private set; }

    public decimal TotalAmount { get; private set; }

    public string CustomerEmail { get; private set; } = string.Empty;

    public string CustomerFirstname { get; private set; } = string.Empty;

    public string CustomerLastname { get; private set; } = string.Empty;

    public string CustomerPhoneNumber { get; private set; } = string.Empty;

    public string ShippingCountry { get; private set; } = string.Empty;

    public string ShippingCity { get; private set; } = string.Empty;

    public string ShippingState { get; private set; } = string.Empty;

    public string ShippingAddress { get; private set; } = string.Empty;

    public OrderStatus OrderStatus { get; private set; }

    public DateTime? PaidAt { get; private set; }

    public DateTime? CancelledAt { get; private set; }

    public ICollection<CartItem> CartItems { get; private set; } = [];

    public static Order CreateNewOrder(Guid userId, decimal totalAmount, string customerEmail, string customerFirstname,
        string customerLastname, string customerPhoneNumber, string shippingCountry, string shippingState,
        string shippingCity, string shippingAddress)
    {
        return new Order
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TotalAmount = totalAmount,
            CustomerEmail = customerEmail,
            CustomerFirstname = customerFirstname,
            CustomerLastname = customerLastname,
            CustomerPhoneNumber = customerPhoneNumber,
            ShippingCountry = shippingCountry,
            ShippingState = shippingState,
            ShippingCity = shippingCity,
            ShippingAddress = shippingAddress,
            OrderStatus = OrderStatus.Processing,
            CreatedOn = DateTime.UtcNow.AddHours(1)
        };
    }
    
    public void AddCartItems(IEnumerable<CartItem> items)
    {
        foreach (var item in items)
        {
            CartItems.Add(item);
        }
    }

    public void SetPaidAt(DateTime dateTime)
    {
        PaidAt = dateTime;
    }

    public void SetOrderStatus(OrderStatus orderStatus)
    {
        OrderStatus = orderStatus;
    }
}