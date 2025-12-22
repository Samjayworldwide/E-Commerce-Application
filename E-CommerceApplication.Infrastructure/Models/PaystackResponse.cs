using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Infrastructure.Models;

[SuppressMessage("ReSharper", "InconsistentNaming")]
[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
public class PaystackResponse
{
    public bool status { get; set; }
    
    public string message { get; set; } = string.Empty;
    
    public required PaystackData data { get; set; }
}