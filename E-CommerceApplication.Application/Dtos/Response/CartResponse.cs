using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Application.Dtos.Response;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class CartResponse
{
    public decimal TotalPrice { get; set; }

    public List<CartItemResponse> CartItemResponses { get; set; } = [];
}