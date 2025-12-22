using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Application.Commands;

[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
public class UserRegistrationCommand
{
    public string Firstname { get; set; } = string.Empty;
    
    public string Lastname { get; set; } = string.Empty;
    
    public string Email { get; set; } = string.Empty;
    
    public string Password { get; set; } = string.Empty;
}