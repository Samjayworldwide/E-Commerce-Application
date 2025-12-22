using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Application.Interfaces;
using E_CommerceApplication.Domain.Enumerations;
using E_CommerceApplication.WebApi.Dtos.Request;
using E_CommerceApplication.WebApi.Mappers;
using E_CommerceApplication.WebApi.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_CommerceApplication.WebApi.Controllers;

[ApiController]
[Route("/api/product")]
[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class ProductController(IProductService productService) : ControllerBase
{
    [Authorize(Roles = "Admin")]
    [HttpPost("create-a-product")]
    [Produces(typeof(ApiResponse<string>))]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> AddProduct([FromForm] CreateProductDto createProductDto)
    {
        var createProductCommand = createProductDto.MapToCreateProductCommand();

        var result = await productService.CreateProductAsync(createProductCommand);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<string>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successResponse = ApiResponse<string>.Success(result.Message, result.ResponseTime);

        return Ok(successResponse);
    }

    [Authorize]
    [HttpGet("get-product-by-id/{id:guid:required}")]
    [Produces(typeof(ApiResponse<ProductResponse>))]
    public async Task<IActionResult> FetchProductById(Guid id)
    {
        var result = await productService.GetProductById(id);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<ProductResponse>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successResponse = ApiResponse<ProductResponse>.Success(result.Message, result.Value!, result.ResponseTime);

        return Ok(successResponse);
    }

    [Authorize]
    [HttpGet("get-all-products/{pageNumber:int}/{pageSize:int}")]
    [Produces(typeof(ApiResponse<List<AllProductResponse>>))]
    public async Task<IActionResult> FetchAllProducts(int pageNumber, int pageSize)
    {
        var result = await productService.GetAllProducts(pageNumber, pageSize);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<List<AllProductResponse>>.Error(result.Message, result.ValidationErrors,
                    result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successResponse =
            ApiResponse<List<AllProductResponse>>.Success(result.Message, result.Value!, result.ResponseTime);

        return Ok(successResponse);
    }

    [Authorize]
    [HttpGet("fetch-all-products-by-category/{category:required}")]
    [Produces(typeof(ApiResponse<List<AllProductResponse>>))]
    public async Task<IActionResult> FetchAllProductsByCategory(Category category)
    {
        var result = await productService.GetAllProductsByCategory(category);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<List<AllProductResponse>>.Error(result.Message, result.ValidationErrors,
                    result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successResponse =
            ApiResponse<List<AllProductResponse>>.Success(result.Message, result.Value!, result.ResponseTime);

        return Ok(successResponse);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("update-a-product/{id:guid:required}")]
    [Produces(typeof(ApiResponse<string>))]
    public async Task<IActionResult> UpdateProduct(Guid id, [FromBody] UpdateProductDto updateProductDto)
    {
        var updateProductCommand = updateProductDto.MapToUpdateProductCommand();

        var result = await productService.UpdateProductAsync(id, updateProductCommand);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<string>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successResponse = ApiResponse<string>.Success(result.Message, result.ResponseTime);

        return Ok(successResponse);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("delete-a-product/{id:guid:required}")]
    [Produces(typeof(ApiResponse<string>))]
    public async Task<IActionResult> DeleteProduct(Guid id)
    {
        var result = await productService.DeleteProductAsync(id);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<string>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successResponse = ApiResponse<string>.Success(result.Message, result.ResponseTime);

        return Ok(successResponse);
    }
}