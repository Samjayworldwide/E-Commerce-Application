using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Application.Commands;

[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
public class UserLoginCommand
{
    public required string Email { get; set; }
    
    public required string Password { get; set; }
}