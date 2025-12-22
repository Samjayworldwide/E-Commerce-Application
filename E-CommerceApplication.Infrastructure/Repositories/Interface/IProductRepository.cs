using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.Infrastructure.Repositories.Interface;

public interface IProductRepository
{
    Task InsertProductAsync(Product product);
    
    Task<bool> ExistsByNameAndCategoryAsync(string name, Category category);
    
    Task<Product?> GetByIdAsync(Guid id);
    
    Task<IEnumerable<Product>> GetAllAsync(int pageNumber, int pageSize);
    
    Task<IEnumerable<Product>> GetAllByCategoryAsync(Category category, int pageNumber, int pageSize);
    
    Task<bool> ExistsByProductNameAndCategoryAndIdNotAsync(string name, Category category, Guid id);
    
    Task<bool> DeleteAsync(Product product);
}