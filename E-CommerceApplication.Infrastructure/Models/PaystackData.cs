using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Infrastructure.Models;

[SuppressMessage("ReSharper", "InconsistentNaming")]
[SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
public class PaystackData
{
    public string authorization_url { get; set; } = string.Empty;
    
    public string access_code { get; set; } = string.Empty;
    
    public string reference { get; set; } = string.Empty;
}