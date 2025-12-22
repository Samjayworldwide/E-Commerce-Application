using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.Application.Common;
using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Application.Extensions;
using E_CommerceApplication.Application.Interfaces;
using E_CommerceApplication.Application.Mappers;
using E_CommerceApplication.Application.Validators;
using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;
using E_CommerceApplication.Infrastructure.CachingInfrastructure;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using E_CommerceApplication.Infrastructure.StorageInfrastructure.Interface;
using Microsoft.Extensions.Logging;

namespace E_CommerceApplication.Application.Implementations;

[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
[SuppressMessage("Performance", "CA1873:Avoid potentially expensive logging")]
public class ProductService(
    IProductRepository productRepository,
    IHybridCachingService hybridCachingService,
    IUnitOfWork unitOfWork,
    IBlobStorageService blobStorageService,
    ILogger<ProductService> logger) : IProductService
{
    public async Task<Result<string>> CreateProductAsync(CreateProductCommand createProductCommand)
    {
        var validationResult = await new CreateProductCommandValidator().ValidateAsync(createProductCommand);

        if (!validationResult.IsValid)
        {
            var validationErrors = validationResult.Errors.Select(x => x.ErrorMessage).ToList();

            return Result<string>.ValidationFailure("Validation error", validationErrors);
        }

        var isExisting =
            await productRepository.ExistsByNameAndCategoryAsync(createProductCommand.Name,
                createProductCommand.Category);

        if (isExisting)
            return Result<string>.Failure("A product with the given name and category already exists");

        var imageUrl = await blobStorageService.UploadAsync(createProductCommand.Image);

        if (string.IsNullOrEmpty(imageUrl))
            return Result<string>.Failure("Unable to upload image to blob");

        var product = Product.CreateNewProduct(createProductCommand.Name, createProductCommand.Description,
            createProductCommand.Price, createProductCommand.Quantity, createProductCommand.Category, imageUrl);

        await productRepository.InsertProductAsync(product);

        var isSaved = await unitOfWork.SaveChangesAsync();

        if (!isSaved)
            return Result<string>.Failure("Failed to create product");

        await SetUpCacheForAddProduct(product);

        return Result<string>.Success("Product created successfully");
    }

    public async Task<Result<ProductResponse>> GetProductById(Guid id)
    {
        var cacheKey = $"{AppExtension.ProductCacheKey}{id.ToString()}";

        return (await hybridCachingService.GetOrSetAsync(cacheKey, async () =>
            {
                logger.LogInformation("Cache miss for product with id {}", id);

                var product = await productRepository.GetByIdAsync(id);

                if (product is null)
                    return Result<ProductResponse>.Failure("Product not found with given identifier");

                var productResponse = ProductMapper.MapToProductResponse(product);

                return Result<ProductResponse>.Success(productResponse, "Product retrieved successfully");
            },
            expiration: TimeSpan.FromMinutes(30)))!;
    }

    public async Task<Result<List<AllProductResponse>>> GetAllProducts(int pageNumber = 1, int pageSize = 10)
    {
        var cacheKey = $"{AppExtension.AllPaginatedProductsCacheKey}p={pageNumber}:s={pageSize}";

        return (await hybridCachingService.GetOrSetAsync(cacheKey, async () =>
        {
            logger.LogInformation("Cache miss, fetching from the database");

            var products = await productRepository.GetAllAsync(pageNumber, pageSize);

            var allProductResponse = products.Select(ProductMapper.MapToAllProductResponse).ToList();

            return Result<List<AllProductResponse>>.Success(allProductResponse, "All products retrieved successfully");
        }, tags: [AppExtension.ProductTag]))!;
    }

    public async Task<Result<List<AllProductResponse>>> GetAllProductsByCategory(Category category, int pageNumber = 1,
        int pageSize = 10)
    {
        var cacheKey =
            $"{AppExtension.AllPaginatedProductsByCategoryCacheKey}{category.ToString()}:p={pageNumber}:s={pageSize}";

        return (await hybridCachingService.GetOrSetAsync(cacheKey, async () =>
        {
            logger.LogInformation("Cache miss for product with category {}", category.ToString());

            var products = await productRepository.GetAllByCategoryAsync(category, pageNumber, pageSize);

            var allProductResponse = products.Select(ProductMapper.MapToAllProductResponse).ToList();

            return Result<List<AllProductResponse>>.Success(allProductResponse,
                "All products retrieved by category successfully");
        }, tags: [category.ToString()]))!;
    }

    public async Task<Result<string>> UpdateProductAsync(Guid id, UpdateProductCommand updateProductCommand)
    {
        var validationResult = await new UpdateProductCommandValidator().ValidateAsync(updateProductCommand);

        if (!validationResult.IsValid)
        {
            var validationErrors = validationResult.Errors.Select(x => x.ErrorMessage).ToList();

            return Result<string>.ValidationFailure("Validation error", validationErrors);
        }

        var product = await productRepository.GetByIdAsync(id);

        if (product is null)
            return Result<string>.Failure("Product not found with given identifier");

        var duplicateExists =
            await productRepository.ExistsByProductNameAndCategoryAndIdNotAsync(updateProductCommand.Name,
                updateProductCommand.Category, id);

        if (duplicateExists)
            return Result<string>.Failure("Product with the given name already exists in the category provided");

        product.UpdateProductDetails(updateProductCommand.Name, updateProductCommand.Description,
            updateProductCommand.Price, updateProductCommand.Quantity, updateProductCommand.Category);

        var isUpdated = await unitOfWork.SaveChangesAsync();

        if (!isUpdated)
            return Result<string>.Failure("unable to update product at the moment. Please try again later");

        await InvalidateCacheAfterProductUpdateOrDelete(product);

        return Result<string>.Success("Product updated successfully");
    }

    public async Task<Result<string>> DeleteProductAsync(Guid id)
    {
        var product = await productRepository.GetByIdAsync(id);

        if (product is null)
            return Result<string>.Failure("Product not found with given identifier");

        var result = await productRepository.DeleteAsync(product);

        if (!result)
            return Result<string>.Failure("Unable to delete this product at the moment");

        await InvalidateCacheAfterProductUpdateOrDelete(product);

        return Result<string>.Success("Product deleted successfully");
    }

    private async Task SetUpCacheForAddProduct(Product product)
    {
        await hybridCachingService.RemoveByTagAsync([AppExtension.ProductTag, product.Category.ToString()]);
    }

    private async Task InvalidateCacheAfterProductUpdateOrDelete(Product product)
    {
        await hybridCachingService.RemoveByTagAsync([AppExtension.ProductTag, product.Category.ToString()]);

        var cacheKey = $"{AppExtension.ProductCacheKey}{product.Id.ToString()}";

        await hybridCachingService.RemoveAsync(cacheKey);
    }
}