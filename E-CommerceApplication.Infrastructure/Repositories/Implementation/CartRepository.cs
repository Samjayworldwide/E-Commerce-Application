using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Infrastructure.Data;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace E_CommerceApplication.Infrastructure.Repositories.Implementation;

public class CartRepository(ApplicationDbContext applicationDbContext) : ICartRepository
{
    public async Task InsertCartAsync(Cart cart)
    {
        await applicationDbContext.Carts.AddAsync(cart);
    }

    public async Task<Cart?> GetCartByUserId(Guid userId)
    {
        var cart = await applicationDbContext.Carts
            .Include(x => x.CartItems)
            .FirstOrDefaultAsync(x => x.UserId == userId);

        return cart;
    }

    public async Task<Cart?> GetCartAndCartItemsAndProductByUserId(Guid userId)
    {
        var cart = await applicationDbContext.Carts
            .Include(c => c.CartItems)
            .ThenInclude(ci => ci.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId);
        
        return cart;
    }
}