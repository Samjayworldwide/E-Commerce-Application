using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Application.Commands;

[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
public class AddToCartCommand
{
    public Guid ProductId { get; set; }
    
    public int Quantity { get; set; }
}