using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Domain.Entities;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Local")]
public class Cart : BaseEntity
{
    public Guid Id { get; private set; }
    
    public Guid UserId { get; private set; }
    
    public User? User { get; private set; }

    public ICollection<CartItem> CartItems { get; private set; } = [];

    public static Cart CreateNewCart(Guid userId)
    {
        return new Cart
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedOn = DateTime.UtcNow.AddHours(1),
        };
    }
    
}