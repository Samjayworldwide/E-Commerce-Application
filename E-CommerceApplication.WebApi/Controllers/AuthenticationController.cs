using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Application.Dtos.Response;
using E_CommerceApplication.Application.Interfaces;
using E_CommerceApplication.WebApi.Dtos.Request;
using E_CommerceApplication.WebApi.Mappers;
using E_CommerceApplication.WebApi.Responses;
using Microsoft.AspNetCore.Mvc;

namespace E_CommerceApplication.WebApi.Controllers;

[ApiController]
[Route("/api/authentication")]
[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
public class AuthenticationController(
    IAuthenticationService authenticationService) : ControllerBase
{
    [HttpPost("create-an-account")]
    [Produces(typeof(ApiResponse<string>))]
    public async Task<IActionResult> CreateAccount([FromBody] UserRegistrationDto userRegistrationDto)
    {
        var userRegistrationCommand = userRegistrationDto.MapToUserRegistrationCommand();

        var result = await authenticationService.RegisterNewUser(userRegistrationCommand);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<string>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successApiResponse = ApiResponse<string>.Success(result.Message, result.ResponseTime);

        return Ok(successApiResponse);
    }

    [HttpPost("login")]
    [Produces(typeof(ApiResponse<LoginResponse>))]
    public async Task<IActionResult> Login([FromBody] UserLoginDto userLoginDto)
    {
        var userLoginCommand = userLoginDto.MapToUserLoginCommand();

        var result = await authenticationService.Login(userLoginCommand);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<LoginResponse>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successApiResponse = ApiResponse<LoginResponse>.Success(result.Message, result.Value!, result.ResponseTime);

        return Ok(successApiResponse);
    }

    [HttpPost("validate-refresh-token-and-generate-new-jwt-token")]
    [Produces(typeof(ApiResponse<LoginResponse>))]
    public async Task<IActionResult> ValidateRefreshToken([FromBody] RefreshTokenDto refreshTokenDto)
    {
        var refreshTokenCommand = refreshTokenDto.MapToRefreshTokenCommand();

        var result = await authenticationService.ValidateRefreshTokenAndGenerateNewJwtToken(refreshTokenCommand);

        if (!result.IsSuccessful)
        {
            var errorApiResponse =
                ApiResponse<LoginResponse>.Error(result.Message, result.ValidationErrors, result.ResponseTime);

            return BadRequest(errorApiResponse);
        }

        var successApiResponse = ApiResponse<LoginResponse>.Success(result.Message, result.Value!, result.ResponseTime);

        return Ok(successApiResponse);
    }
}