using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Infrastructure.Models;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class PaystackRequest
{
    public required string Email { get; set; } = string.Empty;

    public required string Amount { get; set; } = string.Empty;
    
    public required string callback_url  { get; set; } = string.Empty;
}