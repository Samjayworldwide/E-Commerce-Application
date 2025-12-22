using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.Application.Dtos.Response;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class AllOrderResponse
{
    public Guid Id { get; set; }
    
    public decimal TotalAmount { get; set; }

    public string CustomerEmail { get; set; } = string.Empty;

    public string CustomerFirstname { get; set; } = string.Empty;

    public string CustomerLastname { get; set; } = string.Empty;

    public string CustomerPhoneNumber { get; set; } = string.Empty;

    public string ShippingCountry { get; set; } = string.Empty;

    public string ShippingCity { get; set; } = string.Empty;

    public string ShippingState { get; set; } = string.Empty;

    public string ShippingAddress { get; set; } = string.Empty;
    
    public OrderStatus OrderStatus { get; set; }

    public DateTime? PaidAt { get; set; }

    public DateTime? CancelledAt { get; set; }

    public List<CartItemResponse> CartItems { get; set; } = [];
}