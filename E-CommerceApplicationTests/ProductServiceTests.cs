using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.Application.Common;
using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Application.Implementations;
using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;
using E_CommerceApplication.Infrastructure.CachingInfrastructure;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using E_CommerceApplication.Infrastructure.StorageInfrastructure.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace E_CommerceApplicationTests;

[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _productRepoMock = new();
    private readonly Mock<IHybridCachingService> _cacheMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IBlobStorageService> _blobMock = new();
    private readonly Mock<ILogger<ProductService>> _loggerMock = new();

    private ProductService CreateService()
    {
        return new ProductService(
            _productRepoMock.Object,
            _cacheMock.Object,
            _uowMock.Object,
            _blobMock.Object,
            _loggerMock.Object);
    }

    private static Product CreateProduct(
        string name = "ProdA",
        string desc = "Desc",
        decimal price = 10m,
        int qty = 5,
        Category category = Category.Electronics,
        string imageUrl = "https://blob/img.jpg")
    {
        return Product.CreateNewProduct(name, desc, price, qty, category, imageUrl);
    }

    private static IFormFile CreateFakeFormFile(string fileName = "image.jpg", string contentType = "image/jpeg",
        int size = 1024)
    {
        var stream = new MemoryStream(new byte[size]);
        return new FormFile(stream, 0, size, "Image", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    [Fact]
    public async Task CreateProductAsync_ReturnsValidationFailure_WhenInputInvalid()
    {
        var service = CreateService();

        var cmd = new CreateProductCommand
        {
            Name = "",
            Description = "",
            Price = 0m,
            Quantity = 0,
            Category = (Category)999,
            Image = CreateFakeFormFile(contentType: "text/plain", size: 0)
        };

        var result = await service.CreateProductAsync(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Validation error", result.Message);

        Assert.NotEmpty(result.ValidationErrors);
    }

    [Fact]
    public async Task CreateProductAsync_Fails_WhenDuplicateExists()
    {
        _productRepoMock.Setup(r => r.ExistsByNameAndCategoryAsync("ProdA", Category.Electronics))
            .ReturnsAsync(true);

        var service = CreateService();

        var cmd = new CreateProductCommand
        {
            Name = "ProdA",
            Description = "Desc",
            Price = 10m,
            Quantity = 5,
            Category = Category.Electronics,
            Image = CreateFakeFormFile()
        };

        var result = await service.CreateProductAsync(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("A product with the given name and category already exists", result.Message);

        _productRepoMock.Verify(r => r.InsertProductAsync(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task CreateProductAsync_Fails_WhenBlobUploadReturnsEmptyUrl()
    {
        _productRepoMock.Setup(r => r.ExistsByNameAndCategoryAsync(It.IsAny<string>(), It.IsAny<Category>()))
            .ReturnsAsync(false);

        _blobMock.Setup(b => b.UploadAsync(It.IsAny<IFormFile>(), CancellationToken.None)).ReturnsAsync(string.Empty);

        var service = CreateService();

        var cmd = new CreateProductCommand
        {
            Name = "ProdA",
            Description = "Desc",
            Price = 10m,
            Quantity = 5,
            Category = Category.Electronics,
            Image = CreateFakeFormFile()
        };

        var result = await service.CreateProductAsync(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Unable to upload image to blob", result.Message);

        _productRepoMock.Verify(r => r.InsertProductAsync(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task CreateProductAsync_Fails_WhenSaveChangesReturnsFalse()
    {
        _productRepoMock.Setup(r => r.ExistsByNameAndCategoryAsync(It.IsAny<string>(), It.IsAny<Category>()))
            .ReturnsAsync(false);

        _blobMock.Setup(b => b.UploadAsync(It.IsAny<IFormFile>(), CancellationToken.None))
            .ReturnsAsync("http://blob/img");

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(false);

        var service = CreateService();

        var cmd = new CreateProductCommand
        {
            Name = "ProdA",
            Description = "Desc",
            Price = 10m,
            Quantity = 5,
            Category = Category.Electronics,
            Image = CreateFakeFormFile()
        };

        var result = await service.CreateProductAsync(cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Failed to create product", result.Message);

        _productRepoMock.Verify(r => r.InsertProductAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task CreateProductAsync_Succeeds_AndInvalidatesCacheTags()
    {
        _productRepoMock.Setup(r => r.ExistsByNameAndCategoryAsync(It.IsAny<string>(), It.IsAny<Category>()))
            .ReturnsAsync(false);

        _blobMock.Setup(b => b.UploadAsync(It.IsAny<IFormFile>(), CancellationToken.None))
            .ReturnsAsync("http://blob/img");

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(true);

        var service = CreateService();

        var cmd = new CreateProductCommand
        {
            Name = "ProdA",
            Description = "Desc",
            Price = 10m,
            Quantity = 5,
            Category = Category.Electronics,
            Image = CreateFakeFormFile()
        };

        var result = await service.CreateProductAsync(cmd);

        Assert.True(result.IsSuccessful);

        Assert.Equal("Product created successfully", result.Message);

        _productRepoMock.Verify(r => r.InsertProductAsync(It.IsAny<Product>()), Times.Once);

        _uowMock.Verify(u => u.SaveChangesAsync(), Times.Once);

        _cacheMock.Verify(c => c.RemoveByTagAsync(It.Is<List<string>>(tags =>
            tags.Contains("Product") || tags.Contains(nameof(Category.Electronics)))), Times.Once);
    }

    [Fact]
    public async Task GetProductById_ReturnsFailure_WhenNotFound_OnCacheMiss()
    {
        var productId = Guid.NewGuid();

        _productRepoMock.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync((Product?)null);

        _cacheMock.Setup(c => c.GetOrSetAsync(It.IsAny<string>(),
                It.IsAny<Func<Task<Result<ProductResponse>>>>(),
                It.IsAny<TimeSpan?>(), It.IsAny<List<string>?>()))
            .Returns<string, Func<Task<Result<ProductResponse>>>, TimeSpan?, List<string>?>(async (_, factory, _, _) =>
                await factory());

        var service = CreateService();

        var result = await service.GetProductById(productId);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Product not found with given identifier", result.Message);
    }

    [Fact]
    public async Task GetProductById_Succeeds_OnCacheMiss()
    {
        var product = CreateProduct();

        _productRepoMock.Setup(r => r.GetByIdAsync(product.Id)).ReturnsAsync(product);

        _cacheMock.Setup(c => c.GetOrSetAsync(It.IsAny<string>(),
                It.IsAny<Func<Task<Result<ProductResponse>>>>(),
                It.IsAny<TimeSpan?>(), It.IsAny<List<string>?>()))
            .Returns<string, Func<Task<Result<ProductResponse>>>, TimeSpan?, List<string>?>(async (_, factory, _, _) =>
                await factory());

        var service = CreateService();

        var result = await service.GetProductById(product.Id);

        Assert.True(result.IsSuccessful);

        Assert.Equal("Product retrieved successfully", result.Message);

        Assert.NotNull(result.Value);

        Assert.Equal(product.Name, result.Value!.Name);
    }

    [Fact]
    public async Task GetProductById_UsesCacheHit_WhenProvided()
    {
        var cached = Result<ProductResponse>.Success(new ProductResponse
        {
            Name = "Cached",
            Description = "Desc",
            Price = 1m,
            Category = Category.Electronics
        }, "Product retrieved successfully");

        _cacheMock.Setup(c => c.GetOrSetAsync(It.IsAny<string>(),
                It.IsAny<Func<Task<Result<ProductResponse>>>>(),
                It.IsAny<TimeSpan?>(), It.IsAny<List<string>?>()))
            .ReturnsAsync(cached);

        var service = CreateService();

        var result = await service.GetProductById(Guid.NewGuid());

        Assert.True(result.IsSuccessful);

        Assert.Equal("Product retrieved successfully", result.Message);

        Assert.Equal("Cached", result.Value!.Name);

        _productRepoMock.Verify(r => r.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
    }

    // GetAllProducts tests

    [Fact]
    public async Task GetAllProducts_Succeeds_OnCacheMiss()
    {
        var products = new List<Product>
        {
            CreateProduct("A", "Da", 1, 1, Category.Electronics, "url"),
            CreateProduct("B", "Db", 2, 2, Category.Fashion, "url2"),
        };

        _productRepoMock.Setup(r => r.GetAllAsync(1, 10)).ReturnsAsync(products);

        _cacheMock.Setup(c => c.GetOrSetAsync(It.IsAny<string>(),
                It.IsAny<Func<Task<Result<List<AllProductResponse>>>>>(),
                It.IsAny<TimeSpan?>(), It.IsAny<List<string>?>()))
            .Returns<string, Func<Task<Result<List<AllProductResponse>>>>, TimeSpan?, List<string>?>(async (_, factory,
                    _, _) =>
                await factory());

        var service = CreateService();

        var result = await service.GetAllProducts();

        Assert.True(result.IsSuccessful);

        Assert.Equal("All products retrieved successfully", result.Message);

        Assert.Equal(2, result.Value!.Count);
    }

    [Fact]
    public async Task GetAllProducts_UsesCacheHit_WhenProvided()
    {
        var cached = Result<List<AllProductResponse>>.Success(
            [
                new AllProductResponse
                {
                    Id = Guid.NewGuid(), Name = "Cached", Description = "Desc", Price = 1m,
                    Category = Category.Electronics
                }
            ],
            "All products retrieved successfully");

        _cacheMock.Setup(c => c.GetOrSetAsync(It.IsAny<string>(),
                It.IsAny<Func<Task<Result<List<AllProductResponse>>>>>(),
                It.IsAny<TimeSpan?>(), It.IsAny<List<string>?>()))
            .ReturnsAsync(cached);

        var service = CreateService();

        var result = await service.GetAllProducts(2, 5);

        Assert.True(result.IsSuccessful);

        Assert.Equal("All products retrieved successfully", result.Message);

        Assert.Single(result.Value!);

        _productRepoMock.Verify(r => r.GetAllAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetAllProductsByCategory_Succeeds_OnCacheMiss()
    {
        var products = new List<Product>
        {
            CreateProduct("A", "Da", 1, 1, Category.Electronics, "url"),
            CreateProduct("B", "Db", 2, 2, Category.Electronics, "url2"),
        };

        _productRepoMock.Setup(r => r.GetAllByCategoryAsync(Category.Electronics, 1, 10))
            .ReturnsAsync(products);

        _cacheMock.Setup(c => c.GetOrSetAsync(It.IsAny<string>(),
                It.IsAny<Func<Task<Result<List<AllProductResponse>>>>>(),
                It.IsAny<TimeSpan?>(), It.IsAny<List<string>?>()))
            .Returns<string, Func<Task<Result<List<AllProductResponse>>>>, TimeSpan?, List<string>?>(async (_, factory,
                    _, _) =>
                await factory());

        var service = CreateService();

        var result = await service.GetAllProductsByCategory(Category.Electronics);

        Assert.True(result.IsSuccessful);

        Assert.Equal("All products retrieved by category successfully", result.Message);

        Assert.Equal(2, result.Value!.Count);
    }

    [Fact]
    public async Task GetAllProductsByCategory_UsesCacheHit_WhenProvided()
    {
        var cached = Result<List<AllProductResponse>>.Success(
            [
                new AllProductResponse
                {
                    Id = Guid.NewGuid(), Name = "Cached", Description = "Desc", Price = 1m,
                    Category = Category.Electronics
                }
            ],
            "All products retrieved by category successfully");

        _cacheMock.Setup(c => c.GetOrSetAsync(It.IsAny<string>(),
                It.IsAny<Func<Task<Result<List<AllProductResponse>>>>>(),
                It.IsAny<TimeSpan?>(), It.IsAny<List<string>?>()))
            .ReturnsAsync(cached);

        var service = CreateService();

        var result = await service.GetAllProductsByCategory(Category.Electronics, 3, 20);

        Assert.True(result.IsSuccessful);

        Assert.Equal("All products retrieved by category successfully", result.Message);

        Assert.Single(result.Value!);

        _productRepoMock.Verify(r => r.GetAllByCategoryAsync(It.IsAny<Category>(), It.IsAny<int>(), It.IsAny<int>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateProductAsync_ReturnsValidationFailure_WhenInputInvalid()
    {
        var service = CreateService();

        var cmd = new UpdateProductCommand
        {
            Name = "",
            Description = "",
            Price = 0m,
            Quantity = 0,
            Category = (Category)999
        };

        var result = await service.UpdateProductAsync(Guid.NewGuid(), cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Validation error", result.Message);

        Assert.NotEmpty(result.ValidationErrors);
    }

    [Fact]
    public async Task UpdateProductAsync_Fails_WhenProductNotFound()
    {
        _productRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Product?)null);

        var service = CreateService();

        var cmd = new UpdateProductCommand
        {
            Name = "ProdA",
            Description = "Desc",
            Price = 10m,
            Quantity = 5,
            Category = Category.Electronics
        };

        var result = await service.UpdateProductAsync(Guid.NewGuid(), cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Product not found with given identifier", result.Message);
    }

    [Fact]
    public async Task UpdateProductAsync_Fails_WhenDuplicateExists()
    {
        var product = CreateProduct();

        _productRepoMock.Setup(r => r.GetByIdAsync(product.Id)).ReturnsAsync(product);

        _productRepoMock.Setup(r =>
                r.ExistsByProductNameAndCategoryAndIdNotAsync("ProdA", Category.Electronics, product.Id))
            .ReturnsAsync(true);

        var service = CreateService();

        var cmd = new UpdateProductCommand
        {
            Name = "ProdA",
            Description = "Desc",
            Price = 10m,
            Quantity = 5,
            Category = Category.Electronics
        };

        var result = await service.UpdateProductAsync(product.Id, cmd);

        Assert.False(result.IsSuccessful);

        Assert.Equal("Product with the given name already exists in the category provided", result.Message);

        _uowMock.Verify(u => u.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task UpdateProductAsync_Fails_WhenSaveChangesReturnsFalse()
    {
        var product = CreateProduct();

        _productRepoMock.Setup(r => r.GetByIdAsync(product.Id)).ReturnsAsync(product);

        _productRepoMock.Setup(r =>
                r.ExistsByProductNameAndCategoryAndIdNotAsync(It.IsAny<string>(), It.IsAny<Category>(), product.Id))
            .ReturnsAsync(false);

        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(false);

        var service = CreateService();

        var cmd = new UpdateProductCommand
        {
            Name = "NewName",
            Description = "NewDesc",
            Price = 20m,
            Quantity = 10,
            Category = Category.Fashion
        };

        var result = await service.UpdateProductAsync(product.Id, cmd);

        Assert.False(result.IsSuccessful);
        
        Assert.Equal("unable to update product at the moment. Please try again later", result.Message);
    }

    [Fact]
    public async Task UpdateProductAsync_Succeeds_AndInvalidatesCache()
    {
        var product = CreateProduct();
        
        _productRepoMock.Setup(r => r.GetByIdAsync(product.Id)).ReturnsAsync(product);
        
        _productRepoMock.Setup(r =>
                r.ExistsByProductNameAndCategoryAndIdNotAsync(It.IsAny<string>(), It.IsAny<Category>(), product.Id))
            .ReturnsAsync(false);
        
        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(true);

        var service = CreateService();

        var cmd = new UpdateProductCommand
        {
            Name = "NewName",
            Description = "NewDesc",
            Price = 20m,
            Quantity = 10,
            Category = product.Category
        };

        var result = await service.UpdateProductAsync(product.Id, cmd);

        Assert.True(result.IsSuccessful);
        
        Assert.Equal("Product updated successfully", result.Message);

        _cacheMock.Verify(c => c.RemoveByTagAsync(It.Is<List<string>>(tags =>
            tags.Contains("Product") || tags.Contains(product.Category.ToString()))), Times.Once);

        _cacheMock.Verify(c => c.RemoveAsync(It.Is<string>(k => k.Contains(product.Id.ToString()))), Times.Once);
    }

    [Fact]
    public async Task DeleteProductAsync_Fails_WhenProductNotFound()
    {
        _productRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Product?)null);

        var service = CreateService();

        var result = await service.DeleteProductAsync(Guid.NewGuid());

        Assert.False(result.IsSuccessful);
        
        Assert.Equal("Product not found with given identifier", result.Message);
    }

    [Fact]
    public async Task DeleteProductAsync_Fails_WhenRepoDeleteReturnsFalse()
    {
        var product = CreateProduct();
        
        _productRepoMock.Setup(r => r.GetByIdAsync(product.Id)).ReturnsAsync(product);
        
        _productRepoMock.Setup(r => r.DeleteAsync(product)).ReturnsAsync(false);

        var service = CreateService();

        var result = await service.DeleteProductAsync(product.Id);

        Assert.False(result.IsSuccessful);
        
        Assert.Equal("Unable to delete this product at the moment", result.Message);
    }

    [Fact]
    public async Task DeleteProductAsync_Succeeds_AndInvalidatesCache()
    {
        var product = CreateProduct();
        
        _productRepoMock.Setup(r => r.GetByIdAsync(product.Id)).ReturnsAsync(product);
        
        _productRepoMock.Setup(r => r.DeleteAsync(product)).ReturnsAsync(true);

        var service = CreateService();

        var result = await service.DeleteProductAsync(product.Id);

        Assert.True(result.IsSuccessful);
        
        Assert.Equal("Product deleted successfully", result.Message);

        _cacheMock.Verify(c => c.RemoveByTagAsync(It.Is<List<string>>(tags =>
            tags.Contains("Product") || tags.Contains(product.Category.ToString()))), Times.Once);

        _cacheMock.Verify(c => c.RemoveAsync(It.Is<string>(k => k.Contains(product.Id.ToString()))), Times.Once);
    }
}