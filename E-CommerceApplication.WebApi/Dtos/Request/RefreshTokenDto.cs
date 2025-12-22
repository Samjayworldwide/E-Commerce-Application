using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.WebApi.Dtos.Request;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class RefreshTokenDto
{
    public Guid UserId { get; set; }
    
    public required string RefreshToken { get; set; }
}