using E_CommerceApplication.Application.Commands;
using E_CommerceApplication.Application.Common;
using E_CommerceApplication.Application.Dtos.Response;

namespace E_CommerceApplication.Application.Interfaces;

public interface IAuthenticationService
{
    Task<Result<string>> RegisterNewUser(UserRegistrationCommand userRegistrationCommand);

    Task<Result<LoginResponse>> Login(UserLoginCommand userLoginCommand);

    Task<Result<LoginResponse>> ValidateRefreshTokenAndGenerateNewJwtToken(RefreshTokenCommand refreshTokenCommand);
}