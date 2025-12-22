using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Infrastructure.Options;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class JwtSettings
{
    public required string Issuer { get; set; }
    
    public required string Audience { get; set; }
    
    public required string Key { get; set; }
}