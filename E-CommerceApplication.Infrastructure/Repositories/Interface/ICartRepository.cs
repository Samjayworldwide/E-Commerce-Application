using E_CommerceApplication.Domain.Entities;

namespace E_CommerceApplication.Infrastructure.Repositories.Interface;

public interface ICartRepository
{
    Task InsertCartAsync(Cart cart);
    
    Task<Cart?> GetCartByUserId(Guid userId);
    
    Task<Cart?> GetCartAndCartItemsAndProductByUserId(Guid userId);
}