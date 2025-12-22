using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.Application.Common;
using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Domain.Enumerations;

namespace E_CommerceApplication.Application.Interfaces;

public interface IProductService
{
    Task<Result<string>> CreateProductAsync(CreateProductCommand createProductCommand);

    Task<Result<ProductResponse>> GetProductById(Guid id);

    Task<Result<List<AllProductResponse>>> GetAllProducts(int pageNumber = 1, int pageSize = 10);

    Task<Result<List<AllProductResponse>>> GetAllProductsByCategory(Category category, int pageNumber = 1,
        int pageSize = 10);

    Task<Result<string>> UpdateProductAsync(Guid id, UpdateProductCommand updateProductCommand);

    Task<Result<string>> DeleteProductAsync(Guid id);
}