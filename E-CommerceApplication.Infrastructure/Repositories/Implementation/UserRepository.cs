using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;
using E_CommerceApplication.Infrastructure.Data;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace E_CommerceApplication.Infrastructure.Repositories.Implementation;

public class UserRepository(ApplicationDbContext applicationDbContext) : IUserRepository
{
    public async Task InsertUserAsync(User user)
    {
        await applicationDbContext.Users.AddAsync(user);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        var user = await applicationDbContext.Users.FirstOrDefaultAsync(u => u.Email == email);

        return user;
    }

    public async Task<User?> GetByEmailWithOrdersAsync(string email)
    {
        var user = await applicationDbContext.Users
            .Include(x => x.Orders)
            .ThenInclude(x => x.CartItems)
            .ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(u => u.Email == email);

        return user;
    }

    public async Task<bool> ExistsByEmailAsync(string email)
    {
        var result = await applicationDbContext.Users.AnyAsync(u => u.Email == email);

        return result;
    }

    public async Task<User?> GetByIdAsync(Guid id)
    {
        var user = await applicationDbContext.Users
            .Include(x => x.Orders)
            .FirstOrDefaultAsync(u => u.Id == id);

        return user;
    }

    public async Task<User> GetAdmin(Roles role)
    {
        var user = await applicationDbContext.Users.FirstAsync(x => x.Role == role);

        return user;
    }
}