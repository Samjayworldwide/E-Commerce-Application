using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.Application.Dtos.Response;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class AllPaymentResponse
{
    public string CustomerEmail { get; set; } = string.Empty;
    
    public PaymentStatus PaymentStatus { get; set; }
    
    public decimal Amount { get; set; }
}