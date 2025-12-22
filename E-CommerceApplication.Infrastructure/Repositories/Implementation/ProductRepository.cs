using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;
using E_CommerceApplication.Infrastructure.Data;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace E_CommerceApplication.Infrastructure.Repositories.Implementation;

public class ProductRepository(ApplicationDbContext applicationDbContext) : IProductRepository
{
    public async Task InsertProductAsync(Product product)
    {
        await applicationDbContext.Products.AddAsync(product);
        
    }

    public async Task<bool> ExistsByNameAndCategoryAsync(string name, Category category)
    {
        var result = await applicationDbContext.Products.AnyAsync(x => x.Name == name && x.Category == category);

        return result;
    }

    public async Task<Product?> GetByIdAsync(Guid id)
    {
        var product = await applicationDbContext.Products.FirstOrDefaultAsync(x => x.Id == id);

        return product;
    }

    public async Task<IEnumerable<Product>> GetAllAsync(int pageNumber, int pageSize)
    {
        var products = applicationDbContext.Products
            .AsNoTracking()
            .Where(x => x.Quantity != 0);

        var paginatedProducts = await products
            .OrderBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return paginatedProducts;
    }

    public async Task<IEnumerable<Product>> GetAllByCategoryAsync(Category category, int pageNumber, int pageSize)
    {
        var products = applicationDbContext.Products
            .AsNoTracking()
            .Where(x => x.Category == category && x.Quantity != 0);

        var paginatedProducts = await products
            .OrderBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return paginatedProducts;
    }

    public async Task<bool> ExistsByProductNameAndCategoryAndIdNotAsync(string name, Category category, Guid id)
    {
        var result = await applicationDbContext.Products
            .AnyAsync(x => x.Name == name && x.Category == category && x.Id != id);

        return result;
    }

    public async Task<bool> DeleteAsync(Product product)
    {
        applicationDbContext.Products.Remove(product);

        var result = await applicationDbContext.SaveChangesAsync();

        return result > 0;
    }
}