using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.Domain.Entities;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Local")]
public class User : BaseEntity
{
    public Guid Id { get; private set; }

    public string FirstName { get; private set; } = string.Empty;

    public string LastName { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string Password { get; private set; } = string.Empty;

    public string? RefreshToken { get; private set; }

    public DateTime? RefreshTokenExpiryTime { get; private set; }

    public Roles Role { get; private set; }

    public ICollection<Order> Orders { get; private set; } = [];

    public ICollection<Payment> Payments { get; private set; } = [];

    public Cart? Cart { get; private set; }

    public static User Create(string firstname, string lastname, string email, string hashPassword, Roles role)
    {
        return new User
        {
            FirstName = firstname,
            LastName = lastname,
            Email = email,
            Password = hashPassword,
            Role = role,
            CreatedOn = DateTime.UtcNow.AddHours(1)
        };
    }

    public void CreateRefreshToken(string refreshToken, DateTime expiryTime)
    {
        RefreshToken = refreshToken;
        
        RefreshTokenExpiryTime = expiryTime;
        
        ModifiedOn = DateTime.UtcNow.AddHours(1);
    }
}