using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Infrastructure.Options;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class PaystackSettings
{
    public required string BaseUrl { get; set; }
    
    public required string SecretKey { get; set; }
    
    public required string InitializeUrl { get; set; }
    
    public required string VerificationUrl { get; set; }
}