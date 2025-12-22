using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Application.Dtos.Response;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class LoginResponse
{
    public Guid UserId { get; set; }
    
    public required string Firstname { get; set; }
    
    public required string RefreshToken { get; set; }
    
    public required string JwtToken { get; set; }
}