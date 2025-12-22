using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Infrastructure.Data;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace E_CommerceApplication.Infrastructure.Repositories.Implementation;

public class OrderRepository(ApplicationDbContext applicationDbContext) : IOrderRepository
{
    public async Task InsertOrderAsync(Order order)
    {
        await applicationDbContext.AddAsync(order);
    }

    public async Task<IEnumerable<Order>> GetAllUserOrdersAsync(Guid userId, int pageNumber, int pageSize)
    {
        var orders = applicationDbContext.Orders
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Include(x => x.CartItems)
            .ThenInclude(x => x.Product);

        var paginatedOrders = await orders
            .OrderBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return paginatedOrders;
    }
}