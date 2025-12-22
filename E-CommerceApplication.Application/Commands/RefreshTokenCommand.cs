using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Application.Commands;

[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
public class RefreshTokenCommand
{
    public Guid UserId { get; set; }
    
    public required string RefreshToken { get; set; }
}