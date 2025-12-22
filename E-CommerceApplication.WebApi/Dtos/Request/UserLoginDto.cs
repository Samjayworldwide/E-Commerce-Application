using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.WebApi.Dtos.Request;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class UserLoginDto
{
    public required string Email { get; set; }
    
    public required string Password { get; set; }
}