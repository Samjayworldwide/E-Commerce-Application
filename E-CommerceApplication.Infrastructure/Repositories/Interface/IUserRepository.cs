using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.Infrastructure.Repositories.Interface;

public interface IUserRepository
{
    Task InsertUserAsync(User user);
    
    Task<User?> GetByEmailAsync(string email);
    
    Task<User?> GetByEmailWithOrdersAsync(string email);
    
    Task<bool> ExistsByEmailAsync(string email);
    
    Task<User?> GetByIdAsync(Guid id);

    Task<User> GetAdmin(Roles role);
}