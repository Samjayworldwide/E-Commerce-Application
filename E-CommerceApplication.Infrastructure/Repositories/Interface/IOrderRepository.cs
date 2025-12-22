using E_CommerceApplication.Domain.Entities;

namespace E_CommerceApplication.Infrastructure.Repositories.Interface;

public interface IOrderRepository
{
    Task InsertOrderAsync(Order order);
    
    Task<IEnumerable<Order>> GetAllUserOrdersAsync(Guid userId, int pageNumber, int pageSize);
}